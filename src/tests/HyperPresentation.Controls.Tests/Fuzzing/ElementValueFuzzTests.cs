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
                var names = Enumerable.Repeat("Item", items).ToArray();
                using var list = new ListView { Items = names };
                using var listChanges = list.CheckedChanged.SubscribeSafe(static _ => { });
                list.CheckedIndices = missing ? null! : chosen;
                using var tabs = new TabView { TabStripTrailingSpace = number };
                using var pad = new InkPad { Strokes = null! };
                using var tiles = new TileView { Tiles = null! };
                using var tileChanges = tiles.SelectionChanged.SubscribeSafe(static _ => { });
                using var tileOpens = tiles.Activated.SubscribeSafe(static _ => { });
                using var spinner = new ItemSpinner { Items = names };
                using var spins = spinner.SelectionChanged.SubscribeSafe(static _ => { });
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
