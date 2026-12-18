// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Drives a sheet view holding real documents through a real tile renderer with any keys, clicks, drags, wheel turns, zooms, fits,
/// arrangements, page jumps and document swaps, drawing after each, and checks the view stays scrolled within its sheets, on a
/// sheet it has, and that no render thread fails. The element fuzz test gives views no documents, so this is where the sheet
/// handling, the layout, the tile cache and the render scheduler meet any input.
/// </summary>
public sealed class SheetViewFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 16;

    /// <summary>The most sheets in a document.</summary>
    private const int MostSheets = 9;

    /// <summary>The largest side of a sheet in its units.</summary>
    private const float LargestSide = 1200;

    /// <summary>How far outside the view a pointer may land.</summary>
    private const int Margin = 40;

    /// <summary>How far a scroll may sit past its limit, for rounding to whole pixels.</summary>
    private const double Tolerance = 1;

    /// <summary>The documents a run can swap between.</summary>
    private const int Documents = 3;

    /// <summary>What a step does.</summary>
    private enum ViewAction
    {
        /// <summary>Presses a key.</summary>
        Key = 0,

        /// <summary>Clicks the pointer once.</summary>
        Click = 1,

        /// <summary>Drags the pointer across the view.</summary>
        Drag = 2,

        /// <summary>Turns the wheel.</summary>
        Wheel = 3,

        /// <summary>Sets the zoom.</summary>
        Zoom = 4,

        /// <summary>Zooms about the middle.</summary>
        ZoomTo = 5,

        /// <summary>Sets how sheets fit.</summary>
        Fit = 6,

        /// <summary>Sets how sheets are arranged.</summary>
        Arrange = 7,

        /// <summary>Jumps to a sheet.</summary>
        Sheet = 8,

        /// <summary>Swaps the document, or takes it away.</summary>
        Swap = 9,

        /// <summary>Asks for the sheets to be drawn again.</summary>
        Refresh = 10,
    }

    /// <summary>Gets a document's sheet sizes.</summary>
    private static Gen<SheetSize[]> Document { get; } =
        Gen.Select(Gen.Float[1, LargestSide], Gen.Float[1, LargestSide], static (width, height) => new SheetSize(width, height)).Array[0, MostSheets];

    /// <summary>Gets one step.</summary>
    private static Gen<ViewStep> Steps { get; } = Gen.Select(
        Gen.Enum<ViewAction>(),
        FuzzInputs.Key,
        FuzzInputs.Modifiers,
        Gen.Int[-Margin, SheetViewFixture.Side + Margin],
        Gen.Int[-Margin, SheetViewFixture.Side + Margin],
        PropertyValues.Int,
        PropertyValues.Double,
        static (action, key, held, x, y, number, amount) => new ViewStep(action, key, held, x, y, number, amount));

    /// <summary>Verifies that any steps keep the view within its sheets and on one of them, and leave no render thread failed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheViewOnItsSheets()
    {
        var checkedCases = 0;
        Gen.Select(Document.Array[Documents], Steps.Array[0, MostSteps]).Sample(
            (documents, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(documents, steps);
            },
            iter: FuzzCounts.CostlyIterations,
            print: static run => $"documents [{string.Join(" | ", run.Item1.Select(static sizes => string.Join(", ", sizes)))}] steps [{string.Join(", ", run.Item2)}]");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Runs the steps on a view of the first document and checks it after each.</summary>
    /// <param name="documents">The documents' sheet sizes.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool Run(SheetSize[][] documents, ViewStep[] steps)
    {
        var logger = new RecordingLogger();
        using var fixture = new SheetViewFixture(0, true, logger);
        ScriptedSource[] sources = [.. documents.Select(static sizes => new ScriptedSource(sizes.Length) { Sizes = sizes })];
        try
        {
            fixture.View.Source = sources[0];
            Draw(fixture);
            foreach (var step in steps)
            {
                Refusals.Allow(() => Apply(fixture, sources, step));
                Draw(fixture);
                if (!Settled(fixture.View))
                {
                    return false;
                }
            }

            return !Array.Exists(logger.Entries, static entry => entry.Level >= LogLevel.Error);
        }
        finally
        {
            foreach (var source in sources)
            {
                source.Dispose();
            }
        }
    }

    /// <summary>Lays the view out and draws it.</summary>
    /// <param name="fixture">The view and its host.</param>
    private static void Draw(SheetViewFixture fixture)
    {
        _ = ElementLayout.Update(fixture.Host);
        fixture.Paint();
    }

    /// <summary>Runs one step.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="sources">The documents to swap between.</param>
    /// <param name="step">The step.</param>
    private static void Apply(SheetViewFixture fixture, ScriptedSource[] sources, in ViewStep step)
    {
        if (step.Action <= ViewAction.Wheel)
        {
            Input(fixture, step);
            return;
        }

        var view = fixture.View;
        switch (step.Action)
        {
            case ViewAction.Zoom:
            {
                view.Zoom = step.Amount;
                break;
            }

            case ViewAction.ZoomTo:
            {
                view.ZoomTo(step.Amount);
                break;
            }

            case ViewAction.Fit:
            {
                view.Fit = (SheetFit)step.Number;
                break;
            }

            case ViewAction.Arrange:
            {
                view.Arrangement = (SheetArrangement)step.Number;
                break;
            }

            case ViewAction.Sheet:
            {
                view.CurrentSheet = step.Number;
                break;
            }

            case ViewAction.Swap:
            {
                view.Source = step.Number % (Documents + 1) is var pick && pick >= 0 && pick < Documents ? sources[pick] : null;
                break;
            }

            default:
            {
                view.Refresh();
                break;
            }
        }
    }

    /// <summary>Sends the input of one step: a key, a click, a drag or a wheel turn.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="step">The step.</param>
    private static void Input(SheetViewFixture fixture, in ViewStep step)
    {
        switch (step.Action)
        {
            case ViewAction.Key:
            {
                _ = fixture.Press(step.Key, step.Held);
                break;
            }

            case ViewAction.Click:
            {
                _ = fixture.Down(step.X, step.Y);
                _ = fixture.Up(step.X, step.Y);
                break;
            }

            case ViewAction.Drag:
            {
                _ = fixture.Down(step.X, step.Y);
                _ = fixture.Move(step.Y, step.X);
                _ = fixture.Up(step.Y, step.X);
                break;
            }

            default:
            {
                _ = fixture.Send(WindowEventKind.Scrolled, step.X, step.Y, unchecked((uint)step.Number), step.Held);
                break;
            }
        }
    }

    /// <summary>Tells whether a view is scrolled within its sheets and on one of them.</summary>
    /// <param name="view">The view.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Settled(SheetView view)
    {
        var layout = view.Layout;
        var bounds = view.Bounds;
        var withinX = view.ScrollX >= 0 && view.ScrollX <= Math.Max(0, layout.ExtentWidth - bounds.Width) + Tolerance;
        var withinY = view.ScrollY >= 0 && view.ScrollY <= Math.Max(0, layout.ExtentHeight - bounds.Height) + Tolerance;
        var onASheet = layout.Count == 0 || (view.CurrentSheet >= 0 && view.CurrentSheet < layout.Count);
        return withinX && withinY && onASheet;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What it does.</param>
    /// <param name="Key">The key it presses.</param>
    /// <param name="Held">The modifiers held.</param>
    /// <param name="X">The pointer's x.</param>
    /// <param name="Y">The pointer's y.</param>
    /// <param name="Number">The number it sets, or the wheel turn.</param>
    /// <param name="Amount">The zoom it sets.</param>
    private readonly record struct ViewStep(ViewAction Action, Key Key, KeyModifiers Held, int X, int Y, int Number, double Amount);
}
