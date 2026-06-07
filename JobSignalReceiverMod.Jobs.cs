using System.Collections.Generic;
using System.Linq;
using Core.Localization;
using Game.Content.Features.Signals;
using Game.Content.Features.Signals.Channels;
using Game.Core.Map.Simulation;
using Game.Core.Simulation;

#pragma warning disable CS0618 // Mod hooks need the global game managers exposed by shapez 2.

public sealed partial class JobSignalReceiverMod
{
    private static List<SignalOption> BuildSignalOptions()
    {
        ResearchManager research = StaticGameCoreAccessor.G?.Research;
        var options = new List<SignalOption>();
        int randomGoalLineCount = research?.PlayerLevelGoals.RandomGoalLineCount ?? 0;
        for (int i = 0; i < randomGoalLineCount; i++)
        {
            options.Add(new SignalOption(
                "building-details.random-goal.template".T().Bind("index", new RawText(i.ToString())),
                SignalChannelIdGenerator.FromRandomOperatorShape(i)));
        }

        IReadOnlyList<ResearchSideQuestGroup> jobGroups = research?.Layout?.SideQuestGroups;
        int jobCount = jobGroups?.Count ?? 0;
        for (int i = 0; i < jobCount; i++)
        {
            if (!IsCurrentJobTaskAvailable(jobGroups[i], research))
            {
                continue;
            }

            options.Add(new SignalOption(
                "job-signal-receiver.job.template".T().Bind("index", new RawText((i + 1).ToString())),
                JobSignalChannels.FromJobIndex(i)));
        }

        return options;
    }

    private static bool IsCurrentJobTaskAvailable(ResearchSideQuestGroup jobGroup, ResearchManager research)
    {
        return jobGroup.TryGetNextSideQuest(research.Progress, research.UnlockManager, out IResearchUpgrade _);
    }

    private static SignalChannelId EnsureActiveReceiverChannel(GlobalSignalReceiverSimulation simulation)
    {
        var config = (GlobalSignalReceiverConfiguration)ReceiverConfigAccessor.GetValue(simulation);
        SignalChannelId channelId = config.ChannelId;
        if (!JobSignalChannels.TryGetJobIndex(channelId, out int jobIndex))
        {
            return channelId;
        }

        if (IsJobTaskAvailable(jobIndex))
        {
            return channelId;
        }

        SignalChannelId fallbackChannelId = FindFirstAvailableJobChannel();
        if (!JobSignalChannels.IsJobChannel(fallbackChannelId))
        {
            return channelId;
        }

        SignalChannelId updatedChannelId = JobSignalChannels.IsAutoComplete(channelId)
            ? JobSignalChannels.ToAutoCompleteChannelId(fallbackChannelId)
            : fallbackChannelId;
        config.ChannelId = updatedChannelId;
        return updatedChannelId;
    }

    private static bool IsJobTaskAvailable(int jobIndex)
    {
        ResearchManager research = StaticGameCoreAccessor.G?.Research;
        IReadOnlyList<ResearchSideQuestGroup> jobGroups = research?.Layout?.SideQuestGroups;
        return jobGroups != null
            && jobIndex >= 0
            && jobIndex < jobGroups.Count
            && IsCurrentJobTaskAvailable(jobGroups[jobIndex], research);
    }

    private static SignalChannelId FindFirstAvailableJobChannel()
    {
        ResearchManager research = StaticGameCoreAccessor.G?.Research;
        IReadOnlyList<ResearchSideQuestGroup> jobGroups = research?.Layout?.SideQuestGroups;
        int jobCount = jobGroups?.Count ?? 0;
        for (int i = 0; i < jobCount; i++)
        {
            if (IsCurrentJobTaskAvailable(jobGroups[i], research))
            {
                return JobSignalChannels.FromJobIndex(i);
            }
        }

        return default;
    }

    private static void QueueAutoCompleteJobTask(int jobIndex)
    {
        lock (PendingAutoCompleteLock)
        {
            PendingAutoCompleteJobIndices.Add(jobIndex);
        }
    }

    private static void ProcessPendingAutoCompleteJobTasks()
    {
        int[] jobIndices;
        lock (PendingAutoCompleteLock)
        {
            if (PendingAutoCompleteJobIndices.Count == 0)
            {
                return;
            }

            jobIndices = PendingAutoCompleteJobIndices.ToArray();
            PendingAutoCompleteJobIndices.Clear();
        }

        foreach (int jobIndex in jobIndices)
        {
            AutoCompleteAffordableJobTasksOnMainThread(jobIndex);
        }
    }

    private static void AutoCompleteAffordableJobTasksOnMainThread(int jobIndex)
    {
        ResearchManager research = StaticGameCoreAccessor.G?.Research;
        IReadOnlyList<ResearchSideQuestGroup> jobGroups = research?.Layout?.SideQuestGroups;
        if (jobGroups == null || jobIndex < 0 || jobIndex >= jobGroups.Count)
        {
            return;
        }

        ResearchSideQuestGroup jobGroup = jobGroups[jobIndex];
        while (jobGroup.TryGetNextSideQuest(research.Progress, research.UnlockManager, out IResearchUpgrade task)
            && research.UnlockManager.CanUnlock(task))
        {
            if (!research.UnlockManager.TryUnlock(task))
            {
                return;
            }
        }
    }

    private static bool TryGetCurrentJobShapeSignal(int jobIndex, out ISignal signal)
    {
        signal = NullSignal.Instance;
        IGameSessionManagers managers = StaticGameCoreAccessor.G;
        ResearchManager research = managers?.Research;
        IReadOnlyList<ResearchSideQuestGroup> jobGroups = research?.Layout?.SideQuestGroups;
        if (jobGroups == null || jobIndex < 0 || jobIndex >= jobGroups.Count)
        {
            return false;
        }

        if (!jobGroups[jobIndex].TryGetNextSideQuest(research.Progress, research.UnlockManager, out IResearchUpgrade task))
        {
            return false;
        }

        ResearchCostShapes shapeCost = task.Costs.OfType<ResearchCostShapes>().FirstOrDefault();
        if (shapeCost == null)
        {
            return false;
        }

        IShapeIdManager shapeIdManager = ShapeIdManagerAccessor.Get(managers.ShapeRegistry);
        ShapeId shapeId = shapeIdManager.Resolve(shapeCost.ShapeHash);
        signal = BeltItemSignal.From(managers.ShapeRegistry.GetItem(shapeId));
        return true;
    }
}

#pragma warning restore CS0618
