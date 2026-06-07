using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Core.Localization;
using Game.Content.Features.Signals;
using Game.Content.Features.Signals.Channels;
using Game.Content.Features.Signals.Simulation;
using Game.Content.Features.Signals.Tick;
using Game.Core.Map.Simulation;
using Game.Core.Simulation;
using MonoMod.RuntimeDetour;

public sealed partial class JobSignalReceiverMod : IMod
{
    private readonly Hook UpdateHook;
    private readonly Hook ModulesHook;
    private readonly Hook DropdownInitHook;
    private readonly Hook SessionTickHook;
    private static readonly object PendingAutoCompleteLock = new object();
    private static readonly HashSet<int> PendingAutoCompleteJobIndices = new HashSet<int>();

    public JobSignalReceiverMod()
    {
        UpdateHook = new Hook(
            ReflectionAccessorUtils.RequireMethod(
                typeof(GlobalSignalReceiverSimulation),
                nameof(GlobalSignalReceiverSimulation.Update),
                BindingFlags.Instance | BindingFlags.Public),
            ReflectionAccessorUtils.RequireMethod(
                typeof(JobSignalReceiverMod),
                nameof(UpdatePatch),
                BindingFlags.Static | BindingFlags.NonPublic));

        ModulesHook = new Hook(
            ReflectionAccessorUtils.RequireMethod(
                typeof(GlobalSignalReceiverBuildingModuleDataProvider),
                "GetSimulationModules",
                BindingFlags.Instance | BindingFlags.NonPublic),
            ReflectionAccessorUtils.RequireMethod(
                typeof(JobSignalReceiverMod),
                nameof(GetSimulationModulesPatch),
                BindingFlags.Static | BindingFlags.NonPublic));

        DropdownInitHook = new Hook(
            ReflectionAccessorUtils.RequireMethod(
                typeof(HUDSidePanelModuleDropdownSelector),
                nameof(HUDSidePanelModuleDropdownSelector.InitFromData),
                BindingFlags.Instance | BindingFlags.Public),
            ReflectionAccessorUtils.RequireMethod(
                typeof(JobSignalReceiverMod),
                nameof(InitDropdownSelectorPatch),
                BindingFlags.Static | BindingFlags.NonPublic));

        SessionTickHook = new Hook(
            ReflectionAccessorUtils.RequireMethod(
                typeof(GameSessionOrchestrator),
                nameof(GameSessionOrchestrator.Tick),
                BindingFlags.Instance | BindingFlags.Public),
            ReflectionAccessorUtils.RequireMethod(
                typeof(JobSignalReceiverMod),
                nameof(TickPatch),
                BindingFlags.Static | BindingFlags.NonPublic));
    }

    public void Dispose()
    {
        SessionTickHook?.Dispose();
        DropdownInitHook?.Dispose();
        ModulesHook?.Dispose();
        UpdateHook?.Dispose();
    }

    private static void UpdatePatch(
        Action<GlobalSignalReceiverSimulation, Ticks, Ticks> orig,
        GlobalSignalReceiverSimulation self,
        Ticks startTicks,
        Ticks deltaTicks)
    {
        SignalChannelId channelId = EnsureActiveReceiverChannel(self);
        if (!JobSignalChannels.TryGetJobIndex(channelId, out int jobIndex))
        {
            orig(self, startTicks, deltaTicks);
            return;
        }

        if (JobSignalChannels.IsAutoComplete(channelId))
        {
            QueueAutoCompleteJobTask(jobIndex);
        }

        ISignal signal = TryGetCurrentJobShapeSignal(jobIndex, out ISignal currentSignal)
            ? currentSignal
            : NullSignal.Instance;

        int signalCount = SignalSimulation.GetAmountOfSignalsThisUpdate(startTicks, deltaTicks);
        SignalTicks firstSignalTick = SignalTicks.FromTicks(startTicks);
        for (int i = 0; i < signalCount; i++)
        {
            self.OutputConductor.PushSignal(signal, startTicks, new SignalTicks(firstSignalTick.NumOfTicks + i));
        }
    }

    private static void TickPatch(
        Action<GameSessionOrchestrator, float> orig,
        GameSessionOrchestrator self,
        float realDeltaTime)
    {
        orig(self, realDeltaTime);
        ProcessPendingAutoCompleteJobTasks();
    }

    private static IEnumerable<IHUDSidePanelModuleData> GetSimulationModulesPatch(
        Func<GlobalSignalReceiverBuildingModuleDataProvider, BuildingModel, ILocalizedSimulation, GlobalSignalReceiverSimulation, IEnumerable<IHUDSidePanelModuleData>> orig,
        GlobalSignalReceiverBuildingModuleDataProvider self,
        BuildingModel building,
        ILocalizedSimulation localizedSimulation,
        GlobalSignalReceiverSimulation actualSimulation)
    {
        bool replacedDropdown = false;
        foreach (IHUDSidePanelModuleData module in orig(self, building, localizedSimulation, actualSimulation))
        {
            if (module is HUDSidePanelModuleDropdownSelector.Data)
            {
                AutoCompleteDropdownData data = CreateDropdownData(building);
                if (data != null)
                {
                    yield return data;
                }

                replacedDropdown = true;
                continue;
            }

            yield return module;
        }

        if (!replacedDropdown)
        {
            AutoCompleteDropdownData data = CreateDropdownData(building);
            if (data != null)
            {
                yield return data;
            }
        }
    }

    private static AutoCompleteDropdownData CreateDropdownData(BuildingModel building)
    {
        List<SignalOption> options = BuildSignalOptions();
        if (options.Count == 0)
        {
            return null;
        }

        GlobalSignalReceiverConfiguration config = (GlobalSignalReceiverConfiguration)building.Configuration;
        int selectedIndex = EnsureSelectedOption(options, config);

        AutoCompleteDropdownData data = null;
        data = new AutoCompleteDropdownData(
            options.Select(option => option.Text),
            selectedIndex,
            valueIndex =>
            {
                SelectOption(options, config, valueIndex);
                data?.NotifyStateChanged();
            },
            () => JobSignalChannels.IsJobChannel(config.ChannelId),
            () => JobSignalChannels.IsAutoComplete(config.ChannelId),
            value =>
            {
                SetAutoComplete(config, value);
                data?.NotifyStateChanged();
            });
        return data;
    }

    private static int EnsureSelectedOption(List<SignalOption> options, GlobalSignalReceiverConfiguration config)
    {
        SignalChannelId currentManualChannelId = JobSignalChannels.ToManualChannelId(config.ChannelId);
        int selectedIndex = options.FindIndex(option => option.ChannelId == currentManualChannelId);
        if (selectedIndex >= 0)
        {
            return selectedIndex;
        }

        bool wasJobChannel = JobSignalChannels.IsJobChannel(config.ChannelId);
        selectedIndex = wasJobChannel
            ? options.FindIndex(option => JobSignalChannels.IsJobChannel(option.ChannelId))
            : 0;

        if (selectedIndex < 0)
        {
            selectedIndex = 0;
        }

        SignalChannelId fallbackChannelId = options[selectedIndex].ChannelId;
        config.ChannelId = wasJobChannel
            && JobSignalChannels.IsAutoComplete(config.ChannelId)
            && JobSignalChannels.IsJobChannel(fallbackChannelId)
            ? JobSignalChannels.ToAutoCompleteChannelId(fallbackChannelId)
            : fallbackChannelId;
        return selectedIndex;
    }

    private static void SelectOption(List<SignalOption> options, GlobalSignalReceiverConfiguration config, int valueIndex)
    {
        if (valueIndex < 0 || valueIndex >= options.Count)
        {
            return;
        }

        SignalChannelId selectedChannel = options[valueIndex].ChannelId;
        config.ChannelId = JobSignalChannels.IsJobChannel(selectedChannel)
            && JobSignalChannels.IsAutoComplete(config.ChannelId)
            ? JobSignalChannels.ToAutoCompleteChannelId(selectedChannel)
            : selectedChannel;
    }

    private static void SetAutoComplete(GlobalSignalReceiverConfiguration config, bool value)
    {
        if (!JobSignalChannels.TryGetJobIndex(config.ChannelId, out int jobIndex))
        {
            return;
        }

        config.ChannelId = value
            ? JobSignalChannels.FromAutoCompleteJobIndex(jobIndex)
            : JobSignalChannels.FromJobIndex(jobIndex);
    }

    private static void InitDropdownSelectorPatch(
        Action<HUDSidePanelModuleDropdownSelector, IHUDSidePanelModuleData> orig,
        HUDSidePanelModuleDropdownSelector self,
        IHUDSidePanelModuleData rawData)
    {
        orig(self, rawData);
        if (rawData is AutoCompleteDropdownData data)
        {
            AddAutoCompleteToggle(self, data);
        }
    }
}
