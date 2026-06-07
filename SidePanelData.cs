using System;
using System.Collections.Generic;
using Core.Localization;
using Game.Content.Features.Signals.Channels;

internal readonly struct SignalOption
{
    public readonly IText Text;
    public readonly SignalChannelId ChannelId;

    public SignalOption(IText text, SignalChannelId channelId)
    {
        Text = text;
        ChannelId = channelId;
    }
}

internal sealed class AutoCompleteDropdownData : HUDSidePanelModuleDropdownSelector.Data
{
    public event Action StateChanged;

    public readonly Func<bool> CanAutoComplete;
    public readonly Func<bool> GetAutoComplete;
    public readonly Action<bool> SetAutoComplete;

    public AutoCompleteDropdownData(
        IEnumerable<IText> values,
        int currentValueIndex,
        Action<int> onValueChange,
        Func<bool> canAutoComplete,
        Func<bool> getAutoComplete,
        Action<bool> setAutoComplete)
        : base(values, currentValueIndex, onValueChange)
    {
        CanAutoComplete = canAutoComplete;
        GetAutoComplete = getAutoComplete;
        SetAutoComplete = setAutoComplete;
    }

    public void NotifyStateChanged()
    {
        StateChanged?.Invoke();
    }
}
