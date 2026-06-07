using Game.Content.Features.Signals.Channels;

internal static class JobSignalChannels
{
    // Keep custom channel IDs in a high, private range to avoid overlapping built-in receiver channels.
    private const int JobChannelBase = unchecked((int)0x7A000000);
    private const int AutoCompleteJobChannelBase = unchecked((int)0x7A010000);
    private const int MaxJobChannels = 10000;

    public static SignalChannelId FromJobIndex(int index)
    {
        return new SignalChannelId(JobChannelBase + index);
    }

    public static SignalChannelId FromAutoCompleteJobIndex(int index)
    {
        return new SignalChannelId(AutoCompleteJobChannelBase + index);
    }

    public static bool TryGetJobIndex(SignalChannelId channelId, out int index)
    {
        index = channelId.Uid - JobChannelBase;
        if (index >= 0 && index < MaxJobChannels)
        {
            return true;
        }

        index = channelId.Uid - AutoCompleteJobChannelBase;
        return index >= 0 && index < MaxJobChannels;
    }

    public static bool IsAutoComplete(SignalChannelId channelId)
    {
        int index = channelId.Uid - AutoCompleteJobChannelBase;
        return index >= 0 && index < MaxJobChannels;
    }

    public static bool IsJobChannel(SignalChannelId channelId)
    {
        return TryGetJobIndex(channelId, out int _);
    }

    public static SignalChannelId ToManualChannelId(SignalChannelId channelId)
    {
        return TryGetJobIndex(channelId, out int index) ? FromJobIndex(index) : channelId;
    }

    public static SignalChannelId ToAutoCompleteChannelId(SignalChannelId channelId)
    {
        return TryGetJobIndex(channelId, out int index) ? FromAutoCompleteJobIndex(index) : channelId;
    }
}
