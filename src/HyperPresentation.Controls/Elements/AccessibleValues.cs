// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>What each element is set to, as screen readers say it, and how a reader sets a number.</summary>
public static class AccessibleValues
{
    /// <summary>The number of hundredths in a whole.</summary>
    private const double Percent = 100;

    /// <summary>Gets an element's value.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/> for an element with none.</returns>
    public static AccessibleValue? Of(IElement element) => element switch
    {
        Slider slider => new(string.Empty, slider.Value, slider.Minimum, slider.Maximum, slider.Step),
        RangeSlider range => new(
            string.Create(CultureInfo.CurrentCulture, $"{range.Lower} - {range.Upper}"),
            range.ActiveValue,
            range.Minimum,
            range.Maximum,
            range.Step),
        NumberBox number => new(number.Editor.Text, number.Value, number.Minimum, number.Maximum, number.Step),
        ScrollBar bar => new(string.Empty, bar.Value, 0, bar.Most, bar.Step),
        Rating rating => new(string.Empty, rating.Value, 0, rating.Maximum, 1),
        SplitView split => new(string.Empty, Math.Round(split.Position * Percent), 0, Percent, 1),
        ProgressBar { IsIndeterminate: false } progress => Share(progress.Value),
        ProgressRing ring => Share(ring.Value),
        Meter meter => new(string.Empty, meter.Value, 0, meter.Maximum, 0),
        _ => Chosen(element),
    };

    /// <summary>Sets the number of an element whose value is a range.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The number, which the element keeps within its range.</param>
    /// <returns><see langword="true"/> when the element takes a number from a reader.</returns>
    public static bool Set(IElement element, double value)
    {
        if (!double.IsFinite(value) || !ElementInput.IsUsable(element))
        {
            return false;
        }

        switch (element)
        {
            case Slider slider:
            {
                slider.Change(value);
                return true;
            }

            case RangeSlider range:
            {
                range.Change(value);
                return true;
            }

            case NumberBox number:
            {
                number.Change(value);
                return true;
            }

            case ScrollBar bar:
            {
                bar.Change(value);
                return true;
            }

            case Rating { IsReadOnly: false } rating:
            {
                rating.Change((int)Math.Round(Math.Clamp(value, 0, rating.Maximum)));
                return true;
            }

            case SplitView split:
            {
                split.Move(value / Percent);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Makes the value of a share of a whole, said as a percentage.</summary>
    /// <param name="share">The share, from 0 to 1.</param>
    /// <returns>The value.</returns>
    private static AccessibleValue Share(double share) => new(string.Empty, Math.Round(share * Percent), 0, Percent, 0);

    /// <summary>Gets the item highlighted in a combo box's open list, so moving through the list is spoken before an item is chosen.</summary>
    /// <param name="combo">The combo box.</param>
    /// <returns>The item's text, or <see langword="null"/> when its list is closed.</returns>
    private static string? Highlighted(ComboBox combo) =>
        ElementChanges.Owner(combo) is { } host && host.OpenList == combo && (uint)host.ListHighlight < (uint)combo.Items.Count ? combo.Items[host.ListHighlight] : null;

    /// <summary>Gets the value of an element whose value is words: a choice, a date or a time.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    private static AccessibleValue? Chosen(IElement element) => element switch
    {
        ComboBox combo => AccessibleValue.Words(Highlighted(combo) ?? combo.SelectedText),
        SegmentedControl segments => AccessibleValue.Words(segments.SelectedIndex < segments.Items.Count ? segments.Items[segments.SelectedIndex] : string.Empty),
        ItemSpinner spinner => AccessibleValue.Words(spinner.SelectedItem),
        Pager pager => AccessibleValue.Words(string.Create(CultureInfo.CurrentCulture, $"{pager.Page} / {pager.PageCount}")),
        DatePicker picker => AccessibleValue.Words(picker.Shown),
        TimePicker time => AccessibleValue.Words(time.Shown),
        ColorPicker colors => AccessibleValue.Words(ElementColors.NameOf(colors)),
        StepIndicator steps when steps.Current < steps.Steps.Count => AccessibleValue.Words(steps.Steps[steps.Current]),
        Breadcrumb crumbs when crumbs.FocusCrumb < crumbs.Items.Count => AccessibleValue.Words(crumbs.Items[crumbs.FocusCrumb]),
        Canvas { Parent: MediaBar bar } canvas when bar.IsSeek(canvas) =>
            new(bar.SpokenTime, bar.Position.TotalSeconds, 0, bar.Duration.TotalSeconds, bar.EffectiveStep()) { Stamp = bar.AnnouncementCount },

        // A canvas that stands for a slider, as a colour editor's bars do, says its value in its label.
        Canvas { Role: AccessibleRole.Slider } canvas => AccessibleValue.Words(canvas.Label),
        _ => null,
    };
}
