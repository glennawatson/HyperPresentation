// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Sets element values past their ranges, follows their changes and asks trees that may not be shown.</summary>
public sealed class ElementValueFuzzTests
{
    /// <summary>The most items.</summary>
    private const int MostItems = 3;

    /// <summary>The hours in a day.</summary>
    private const int Hours = 24;

    /// <summary>The largest hour or minute typed.</summary>
    private const int Largest = 30;

    /// <summary>The minutes in an hour.</summary>
    private const int Minutes = 60;

    /// <summary>Takes a range past the largest width on both sides of it.</summary>
    private const int Halves = 2;

    /// <summary>The widest ink.</summary>
    private const double MostInk = 32;

    /// <summary>How close two widths must be to be the same.</summary>
    private const double Close = 1e-9;

    /// <summary>Verifies that values past their ranges are kept in range, and changes are followed, whether or not there are items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_AreKeptInRange()
    {
        var checkedCases = 0;
        var rows = Gen.Int[-1, MostItems].Array[0, MostItems];
        Gen.Select(Gen.Int[0, MostItems], rows, Gen.Double.Special, Gen.Bool, Gen.Int[0, Largest]).Sample(
            (items, chosen, number, missing, digit) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                string[] names = [.. Enumerable.Repeat("Item", items)];
                using var list = new ListView { Items = names };
                using var listChanges = list.CheckedIndicesChanged.SubscribeSafe(static _ => { });
                list.CheckedIndices = missing ? null! : chosen;
                using var tabs = new TabView { TabStripTrailingSpace = number };
                using var pad = new InkPad { Strokes = null! };
                using var tiles = new TileView { Tiles = null! };
                using var tileChanges = tiles.SelectedIndexChanged.SubscribeSafe(static _ => { });
                using var tileOpens = tiles.Activated.SubscribeSafe(static _ => { });
                using var spinner = new ItemSpinner { Items = names };
                using var spins = spinner.SelectedIndexChanged.SubscribeSafe(static _ => { });
                using var split = new SplitView();
                using var splits = split.PositionChanged.SubscribeSafe(static _ => { });
                split.Position = number;
                using var canvas = new Canvas();
                using var scrolls = canvas.ScrollChanged.SubscribeSafe(static _ => { });
                var box = new NumberBox { Step = number };
                using var picker = new TimePicker(CultureInfo.GetCultureInfo(missing ? "en-US" : "de-DE"));
                using var times = picker.TimeChanged.SubscribeSafe(static _ => { });
                picker.TypeDigit(new(digit % Hours, 0), digit % (MostItems * MostItems));
                picker.TypeDigit(new(digit % Hours, 0), digit % (MostItems * MostItems));
                var page = box.PageStep;
                box.Dispose();
                return list.CheckedIndices.All(row => row >= 0 && row < items) && tabs.TabStripTrailingSpace >= 0
                    && pad.Strokes.Count == 0 && tiles.Tiles.Count == 0 && tabs.HoveredIndex == -1 && (page > 0 || !double.IsFinite(number));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any ink width is kept in range and any time is written the way the clock of either kind shows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInkWidthAndTime_AreShownInRange()
    {
        var checkedCases = 0;
        var width = Gen.OneOf(Gen.Double.Special, Gen.Double[0, Largest * Halves], Gen.Const(double.NaN));
        Gen.Select(width, Gen.Int[0, Hours - 1], Gen.Int[0, Minutes - 1], Gen.Bool).Sample(
            (ink, hour, minute, halfDays) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var pad = new InkPad();
                var usual = pad.InkWidth;
                pad.InkWidth = ink;
                var first = pad.InkWidth;
                pad.InkWidth = ink;
                using var picker = new TimePicker(CultureInfo.GetCultureInfo(halfDays ? "en-US" : "de-DE"));
                var time = new TimeOnly(hour, minute);
                picker.Time = time;
                var expected = time.ToString(picker.TwelveHours ? "h:mm tt" : "HH:mm", CultureInfo.InvariantCulture);
                return Math.Abs(first - pad.InkWidth) < Close && first is >= 1 and <= MostInk && (!double.IsNaN(ink) || Math.Abs(first - usual) < Close)
                    && picker.Shown == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a list opens its chosen row only while enabled and chosen, and a scroll bar keeps any size at least zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRowAndSize_AreOpenedAndKept()
    {
        var checkedCases = 0;
        var range = Gen.Int[-MostItems, MostItems];
        Gen.Select(Gen.Bool, Gen.Int[-1, MostItems], Gen.OneOf(Gen.Double.Special, Gen.Double[-Largest, Largest]), Gen.Select(range, range, range), Gen.Bool).Sample(
            (enabled, row, size, slid, named) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var slider = new Slider { Minimum = slid.Item1, Maximum = slid.Item2, Step = slid.Item3 };
                var steps = slider.Step > 0 && slider.Maximum > slider.Minimum ? (int)Math.Round((slider.Maximum - slider.Minimum) / slider.Step) : 0;
                using var button = new ToolButton { AccessibleName = named ? "Save" : null! };
                if (slider.Steps != steps || button.AccessibleName != (named ? "Save" : string.Empty))
                {
                    return false;
                }

                using var list = new ListView { Items = [.. Enumerable.Repeat("Item", MostItems)], IsEnabled = enabled };
                list.Choose(row);
                var opened = 0;
                using var activated = list.Activated.SubscribeSafe(_ => opened++, static _ => { });
                list.Activate();
                using var scroll = new ScrollBar { Maximum = size };
                var first = scroll.Maximum;
                scroll.Maximum = size;
                return opened == (enabled && list.SelectedIndex >= 0 ? 1 : 0)
                    && first >= 0 && double.IsFinite(first) && Math.Abs(first - scroll.Maximum) < Close;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a tree that is not shown, or has no heading given, still answers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTree_ShownOrNot_Answers()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Bool, Gen.Bool, Gen.Int).SampleAsync(
            async (shown, titled, colour) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Largest, Largest);
                using var column = new Column();
                using var loose = new Column();
                var ui = shown ? UiWindow.Attach(window, column, new("Asked", Largest, Largest)) : null;
                var root = shown ? column : loose;
                var pasted = await ClipboardViews.Paste(root).FirstAsync();
                _ = ElementChanges.LoggerOf(root);
                if (ui is null)
                {
                    return pasted is null;
                }

                if (titled)
                {
                    ui.Host.Clipboard = null;
                }

                using var foreign = new ImageView();
                var refused = false;
                try
                {
                    await ui.PlayVideoAsync(foreign, "video", CancellationToken.None);
                }
                catch (InvalidOperationException)
                {
                    refused = true;
                }

                _ = await ClipboardViews.Paste(root).FirstAsync();
                using var asked = ColorDialogs.ShowDrawn(ui.Host, titled ? "Colour" : null!, (uint)colour).SubscribeSafe(static _ => { });
                ui.Draw();
                var message = new MessageRequest("Title", "Text", MessageKind.Information, (MessageButtons)((uint)colour % ((int)MessageButtons.YesNoCancel + 1)));
                using var answered = MessageDialogs.ShowDrawn(ui.Host, message).SubscribeSafe(static _ => { });
                ui.Draw();
                var drawn = ui.Host.Dialog is not null;
                ui.Dispose();
                try
                {
                    await ui.PlayVideoAsync(foreign, "video", CancellationToken.None);
                    refused = false;
                }
                catch (InvalidOperationException)
                {
                    // A closed window plays nothing.
                }

                return refused && drawn;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
