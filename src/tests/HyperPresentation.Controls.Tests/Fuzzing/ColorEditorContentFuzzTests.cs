// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the parts of a colour editor take any run of pointer events: the colour stays in range, dragging ends with the button, and the preview takes nothing.</summary>
public sealed class ColorEditorContentFuzzTests
{
    /// <summary>The width of the window.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const int WindowHeight = 600;

    /// <summary>The farthest from the window a point is.</summary>
    private const int Far = 2000;

    /// <summary>The most events in a run.</summary>
    private const int MostEvents = 12;

    /// <summary>The largest hue, in degrees.</summary>
    private const int FullTurn = 360;

    /// <summary>The largest alpha.</summary>
    private const int MostAlpha = 255;

    /// <summary>Gets one pointer event: a press, a move or a release of any button, at any point.</summary>
    private static Gen<WindowEvent> Events { get; } = Gen.Select(
        Gen.OneOf(WindowEventKind.PointerDown, WindowEventKind.PointerMoved, WindowEventKind.PointerUp),
        Gen.Int[-Far, Far],
        Gen.Int[-Far, Far],
        Gen.OneOf((uint)PointerButtons.Left, (uint)PointerButtons.Right, (uint)PointerButtons.Middle, 0U),
        static (kind, x, y, buttons) => new WindowEvent(kind, x, y, buttons, 0));

    /// <summary>Verifies after any pointer events on any part the hue, saturation and value stay between 0 and 1, the alpha between 0 and 255, and a release ends the drag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Handle_AnyPointerEvents_KeepTheColorInRangeAndEndTheDrag()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ColorEditorPart>(), Events.Array[1, MostEvents]).Sample(
            (part, events) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new ColorEditor();
                var column = new Column();
                column.Add(editor);
                using var driver = new ElementDriver(column, WindowWidth, WindowHeight);
                var canvas = CanvasOf(editor, part);
                var content = (ColorEditorContent)canvas.Content!;
                foreach (var windowEvent in events)
                {
                    var taken = ElementColorEditors.Handle(content, windowEvent, canvas.Bounds);
                    var hsv = editor.Hsv;
                    var inRange = hsv.Hue >= 0 && hsv.Hue <= FullTurn && hsv.Saturation >= 0 && hsv.Saturation <= 1 && hsv.Value >= 0 && hsv.Value <= 1 && editor.Alpha is >= 0 and <= MostAlpha;
                    var ended = windowEvent.Kind != WindowEventKind.PointerUp || !taken || !content.IsDragging;
                    var previewTakesNothing = part != ColorEditorPart.Preview || !taken;
                    if (!inRange || !ended || !previewTakesNothing)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a content holds the editor and part it was made for, starts not dragging, and can be let go of twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_AnyPart_HoldsTheEditorAndPart()
    {
        var checkedCases = 0;
        Gen.Enum<ColorEditorPart>().Sample(
            part =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new ColorEditor();
                var content = ColorEditorContent.Of(editor, part);
                var held = ReferenceEquals(content.Editor, editor) && content.Part == part && !content.IsDragging;
                content.IsDragging = true;
                var set = content.IsDragging;
                content.Dispose();
                content.Dispose();
                return held && set;
            },
            iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Gets the canvas an editor shows a part in.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="part">The part.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CanvasOf(ColorEditor editor, ColorEditorPart part) => part switch
    {
        ColorEditorPart.Square => editor.Square,
        ColorEditorPart.Bar => editor.Bar,
        ColorEditorPart.AlphaBar => editor.AlphaBar,
        _ => editor.Preview,
    };
}
