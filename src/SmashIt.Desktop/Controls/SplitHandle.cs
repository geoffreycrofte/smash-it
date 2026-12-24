using Avalonia.Automation.Peers;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace SmashIt.Desktop.Controls;

/// <summary>
/// The divider's handle in the before/after view: a value from 0 (all "after") to 100 (all "before"), moved with the
/// arrow keys, Home and End. Screen readers see a slider. The mouse is handled by the window: it can grab anywhere.
/// </summary>
public sealed class SplitHandle : RangeBase
{
    private const double KeyStep = 5;
    private const double FineKeyStep = 1;

    static SplitHandle()
    {
        FocusableProperty.OverrideDefaultValue<SplitHandle>(true);
        MaximumProperty.OverrideDefaultValue<SplitHandle>(100);
        ValueProperty.OverrideDefaultValue<SplitHandle>(50);
        SmallChangeProperty.OverrideDefaultValue<SplitHandle>(FineKeyStep);
        LargeChangeProperty.OverrideDefaultValue<SplitHandle>(KeyStep);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        var step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? FineKeyStep : KeyStep;
        double? value = e.Key switch
        {
            Key.Left or Key.Down => Value - step,
            Key.Right or Key.Up => Value + step,
            Key.Home => Minimum,
            Key.End => Maximum,
            _ => null,
        };
        if (value is not { } moved) return;
        Value = moved; // kept between Minimum and Maximum by RangeBase
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(SplitHandle owner) : RangeBaseAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
    }
}
