// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Drags a sheet view's scroll bars and sheets, chooses spans, shows areas and reveals points, with an overlay or none.</summary>
public sealed class SheetGestureFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 20;

    /// <summary>The most sheets in a document.</summary>
    private const int MostSheets = 7;

    /// <summary>The largest side of a sheet in its units.</summary>
    private const int LargestSide = 2000;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 13;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>How far outside the view a point may land.</summary>
    private const int Margin = 24;

    /// <summary>The keys that move a sheet view.</summary>
    private static readonly Key[] Keys =
    [
        Key.Up, Key.Down, Key.Left, Key.Right, Key.PageUp, Key.PageDown, Key.Space, Key.Home, Key.End, Key.Plus, Key.Minus, Key.Digit0, Key.Escape, Key.A,
    ];

    /// <summary>Gets a document's sheet sizes, often one shape repeated, sometimes very wide or tall.</summary>
    private static Gen<SheetSize[]> Document { get; } =
        Gen.Select(Gen.Int[0, LargestSide], Gen.Int[0, LargestSide], static (width, height) => new SheetSize(width, height)).Array[0, MostSheets];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Int[0, Kinds],
        Gen.Int[-Margin, SheetViewFixture.Side + Margin],
        Gen.Int[-Margin, SheetViewFixture.Side + Margin],
        Gen.Int[0, Choices],
        static (kind, x, y, number) => new Step(kind, x, y, number));

    /// <summary>Verifies any run of gestures keeps the view within its sheets and on one of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGestures_KeepTheViewOnItsSheets()
    {
        var checkedCases = 0;
        Gen.Select(Document, Steps.Array[1, MostSteps], Gen.Bool).Sample(
            (sheets, steps, rendered) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(sheets, steps, rendered);
            },
            iter: FuzzCounts.CostlyIterations,
            print: static run => $"sheets [{string.Join(", ", run.Item1)}] steps [{string.Join(", ", run.Item2)}] rendered {run.Item3}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any keys with any modifiers, on any document however arranged, keep the view on its sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeys_KeepTheViewOnItsSheets()
    {
        var checkedCases = 0;
        var press = Gen.Select(Gen.Int[0, Keys.Length - 1], Gen.Int[0, (int)(KeyModifiers.Shift | KeyModifiers.Control)]);
        var documents = Gen.Frequency(
            (FuzzCounts.Common, Document),
            (FuzzCounts.Rare, Gen.Int[0, LargestSide].Select(static height => new SheetSize(0, height)).Array[0, MostSheets]));
        Gen.Select(documents, press.Array[1, MostSteps], Gen.Int[0, 1 + 1], Gen.Int[0, 1 + 1]).Sample(
            (sheets, presses, arrangement, fit) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new SheetViewFixture(0, false, new RecordingLogger());
                using var source = new ScriptedSource(sheets.Length) { Sizes = sheets };
                var view = fixture.View;
                view.Source = source;
                view.Arrangement = (SheetArrangement)arrangement;
                view.Fit = (SheetFit)fit;
                Draw(fixture);
                var held = true;
                foreach (var (key, modifiers) in presses)
                {
                    if (modifiers == 0)
                    {
                        // A scroll that is not a number is taken back to the start.
                        view.ScrollX = double.NaN;
                        view.ScrollY = double.NaN;
                        _ = ElementSheets.ScrollBy(view, 1, 1);
                    }

                    _ = ElementSheets.Key(fixture.Host, view, Keys[key], (KeyModifiers)modifiers);
                    for (var x = -SheetViewFixture.Side; x < SheetViewFixture.Side + SheetViewFixture.Side; x += 1 + 1)
                    {
                        _ = view.Layout.NearestTo(x + view.ScrollX, view.ScrollY + modifiers);
                    }

                    Draw(fixture);
                    held &= view.Layout.Count == 0 || (view.CurrentSheet >= 0 && view.CurrentSheet < view.Layout.Count);
                }

                return held;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Takes steps against a view of a document.</summary>
    /// <param name="sheets">The sheet sizes.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="rendered">Whether the view has a renderer.</param>
    /// <returns><see langword="true"/> when the view stayed on a sheet it has.</returns>
    private static bool Run(SheetSize[] sheets, Step[] steps, bool rendered)
    {
        using var fixture = new SheetViewFixture(0, rendered, new RecordingLogger());
        using var source = new ScriptedSource(sheets.Length) { Sizes = sheets };
        using var zooms = fixture.View.ZoomChanged.SubscribeSafe(static _ => { });
        using var reached = fixture.View.CurrentSheetChanged.SubscribeSafe(static _ => { });
        using var clicks = fixture.View.SheetClicked.SubscribeSafe(static _ => { });
        using var asked = fixture.View.ContextRequested.SubscribeSafe(static _ => { });
        using var spans = fixture.View.SpanChosen.SubscribeSafe(static _ => { });
        using var spare = new SheetRenderer(new CpuSurfaceFactory());
        using var small = new SheetRenderer(new CpuSurfaceFactory(), steps.Length, 1);
        var ahead = new FuzzSheetSource(sheets.Length, new(0, 0, true));
        fixture.View.Source = source;
        SheetRenderer?[] renderers = [fixture.View.Renderer, spare, small, null];
        Draw(fixture);
        var held = true;
        foreach (var step in steps)
        {
            var view = fixture.View;
            if (step.Kind == Kinds)
            {
                view.Renderer = renderers[step.Number % renderers.Length];
                view.Label = step.Number % (1 + 1) == 0 ? "Pages" : null!;
                view.Source = (step.Number % Margin) switch
                {
                    0 => null,
                    1 => ahead,
                    _ => source,
                };
                view.Refresh();
                _ = spare.Collect();
                _ = small.Collect();
            }

            Refusals.Allow(() => Take(fixture, step));
            Draw(fixture);
            held &= view.Layout.Count == 0 || (view.CurrentSheet >= 0 && view.CurrentSheet < view.Layout.Count);
        }

        if (sheets.Length % (1 + 1) == 0)
        {
            fixture.View.Renderer = null;
            fixture.View.Dispose();
        }

        return held;
    }

    /// <summary>Lays the view out and draws it.</summary>
    /// <param name="fixture">The view and its host.</param>
    private static void Draw(SheetViewFixture fixture)
    {
        _ = ElementLayout.Update(fixture.Host);
        fixture.Paint();
    }

    /// <summary>Takes one step: input, or something the app does.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="step">The step.</param>
    private static void Take(SheetViewFixture fixture, Step step)
    {
        var view = fixture.View;
        var held = (KeyModifiers)(step.Number % Kinds);
        switch (step.Kind)
        {
            case 0:
            {
                _ = fixture.Press(Keys[step.Number % Keys.Length], held);
                break;
            }

            case 1:
            {
                _ = fixture.Down(step.X, step.Y);
                break;
            }

            case 1 + 1:
            {
                _ = fixture.Move(step.X, step.Y);
                break;
            }

            case 1 + 1 + 1:
            {
                _ = fixture.Up(step.X, step.Y);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                var turn = (step.Number % Kinds) - (Kinds / (1 + 1));
                _ = ElementInput.Scrolled(fixture.Host, new(0, turn, held));
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                DragBar(fixture, step);
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                Disturb(fixture, view, step);
                break;
            }

            default:
            {
                Ask(fixture, view, step);
                break;
            }
        }
    }

    /// <summary>Presses on a scroll bar, drags and lets go.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="step">The step, which chooses the bar and where along it.</param>
    private static void DragBar(SheetViewFixture fixture, Step step)
    {
        var look = fixture.Host.Look;
        var down = step.Number % (1 + 1) == 0;
        var bar = down ? ElementSheets.BarDown(look, fixture.View) : ElementSheets.BarAcross(look, fixture.View);
        var share = step.Number / (double)Choices;
        var x = (int)(down ? bar.X + (bar.Width / (1 + 1)) : bar.X + (bar.Width * share));
        var y = (int)(down ? bar.Y + (bar.Height * share) : bar.Y + (bar.Height / (1 + 1)));
        _ = fixture.Down(x, y);
        _ = fixture.Move(step.X, step.Y);
        _ = fixture.Up(step.X, step.Y);
    }

    /// <summary>Sends other events, moves the clock, changes the look and leaves a scroll that is not a number.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="view">The view.</param>
    /// <param name="step">The step.</param>
    private static void Disturb(SheetViewFixture fixture, SheetView view, Step step)
    {
        var pointer = new PointerInput(step.X, step.Y, step.Number % (1 + 1) == 0 ? PointerButtons.Right : PointerButtons.Left, KeyModifiers.None);
        _ = (step.Number % (1 + 1 + 1)) switch
        {
            0 => ElementInput.PointerCancelled(fixture.Host, pointer),
            1 => ElementInput.PointerLeft(fixture.Host),
            _ => ElementInput.KeyUp(fixture.Host, new(Key.Space, KeyModifiers.None)),
        };
        fixture.Host.Clock += step.Number / (double)Choices;
        fixture.Host.Look = fixture.Host.Look with { ReduceMotion = step.X > 0 };
        view.IsEnabled = (step.Number & Margin) == 0;
        view.AskContextAt(default);
        view.Clicked(new(step.Number % MostSheets, step.X, step.Y));
        view.Chose(default);
        view.Zoom = step.Number % Margin == 0 ? double.NaN : view.Zoom;
        view.Tone = step.X > 0 ? new SheetTone((uint)step.Number, 0) : null!;
        view.Marks = step.Y > 0 ? view.Marks : null!;
        view.ShownArea = step.X % Margin == 0 ? default : new(0, step.X, step.Y, Margin, Margin);
        view.ScrollX = step.Number % Margin == 0 ? double.NaN : view.ScrollX;
        view.ScrollY = step.Number % Margin == 0 ? double.PositiveInfinity : view.ScrollY;
    }

    /// <summary>Does what an app does with a view.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="view">The view.</param>
    /// <param name="step">The step.</param>
    private static void Ask(SheetViewFixture fixture, SheetView view, Step step)
    {
        var sheet = (step.Number % (MostSheets + (1 + 1))) - 1;
        SheetArea area = new(sheet, step.X, step.Y, step.Number - (Choices / Kinds), step.Number);
        switch (step.Kind)
        {
            case Kinds - 1:
            {
                view.ShownArea = area;
                ElementSheets.FillWith(fixture.Host.Look, view, area);
                break;
            }

            case Kinds - (1 + 1):
            {
                ElementSheets.Reveal(fixture.Host, view, new(sheet, step.X, step.Y));
                _ = ElementSheets.PlaceOf(view, sheet);
                _ = ElementSheets.PointAt(view, step.X, step.Y);
                _ = ElementSheets.ScrollBy(view, step.X, step.Y);
                break;
            }

            case Kinds - (1 + 1 + 1):
            {
                view.Overlay = step.Number % (1 + 1) == 0 ? new FuzzOverlay(step.X > 0) : null;
                view.PointerMode = (SheetPointerMode)(step.Number % Kinds % (1 + 1));
                break;
            }

            case Kinds - (1 + 1 + 1 + 1):
            {
                view.Arrangement = (SheetArrangement)(step.Number % (Kinds / (1 + 1 + 1)));
                view.Fit = (SheetFit)(step.Number % (1 + 1 + 1));
                break;
            }

            case Kinds - (1 + 1 + 1 + 1 + 1):
            {
                view.CurrentSheet = sheet;
                view.ZoomTo(step.Number / (double)Margin);
                break;
            }

            default:
            {
                view.Marks =
                [
                    new(sheet, step.X, step.Y, step.Number, step.Number, (SheetMarkKind)(step.Number % (1 + 1 + 1))),
                    new(view.CurrentSheet, step.X, step.Y, step.Number % Margin, Margin, (SheetMarkKind)(step.X & 1)),
                ];
                view.PointerMode = SheetPointerMode.Choose;
                break;
            }
        }
    }

    /// <summary>An overlay that draws nothing, and takes the pointer or leaves it.</summary>
    /// <param name="takes">Whether it takes what it is offered.</param>
    private sealed class FuzzOverlay(bool takes) : ISheetOverlay
    {
        /// <inheritdoc/>
        public void Paint(IFramePass pass, in SheetPlace place)
        {
        }

        /// <inheritdoc/>
        public bool PointerDown(in PointerInput pointer, in SheetPoint point) => takes;

        /// <inheritdoc/>
        public bool PointerMoved(in PointerInput pointer, in SheetPoint point) => takes;

        /// <inheritdoc/>
        public bool KeyDown(in KeyInput key) => takes;
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="X">The pointer's x.</param>
    /// <param name="Y">The pointer's y.</param>
    /// <param name="Number">A number it uses.</param>
    private sealed record Step(int Kind, int X, int Y, int Number);
}
