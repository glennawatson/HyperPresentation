// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives every painter's measuring methods generated text and counts.</summary>
public sealed class PainterMeasureFuzzTests
{
    /// <summary>The most rows or characters measured.</summary>
    private const int MostCount = 60;

    /// <summary>How the painters measure text on a look.</summary>
    private static readonly TextMeasure[] TextMeasures =
    [
        new("Button", ButtonPainter.Measure),
        new("Button with glyph", static (look, text) => ButtonPainter.Measure(look, text, true)),
        new("Check box", CheckPainter.Measure),
        new("Switch", SwitchPainter.Measure),
        new("Expander", ExpanderPainter.Measure),
        new("Link", LinkPainter.Measure),
        new("Menu button", static (look, text) => MenuButtonPainter.Measure(look, text, false)),
        new("Menu button with glyph", static (look, text) => MenuButtonPainter.Measure(look, text, true)),
        new("Tool button", ToolButtonPainter.Measure),
        new("Tool button with glyph", static (look, text) => ToolButtonPainter.Measure(look, text, true)),
        new("Tooltip", TooltipPainter.Measure),
        new("Badge", FeedbackPainter.MeasureBadge),
        new("Empty title", static (look, text) => FeedbackPainter.MeasureEmpty(look, text, string.Empty)),
        new("Empty message", static (look, text) => FeedbackPainter.MeasureEmpty(look, string.Empty, text)),
        new("Information bar title", static (look, text) => InfoBarPainter.Measure(look, text, string.Empty, false)),
        new("Information bar message", static (look, text) => InfoBarPainter.Measure(look, string.Empty, text, true)),
        new("Segments", static (look, text) => SegmentPainter.Measure(look, [text])),
    ];

    /// <summary>How the painters measure a count of rows or characters on a look.</summary>
    private static readonly CountMeasure[] CountMeasures =
    [
        new("List", ListPainter.Measure),
        new("Text field", TextFieldPainter.Measure),
        new("Combo box", static (look, characters) => ComboBoxPainter.Measure(look, characters)),
    ];

    /// <summary>Gets text that is never null, mixing hostile fragments with random strings.</summary>
    private static Gen<string> Text => FuzzValues.Text.Select(static text => text ?? string.Empty);

    /// <summary>Verifies any text measures to a finite size that is never negative, and the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_MeasuresToAFiniteSteadySize()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(TextMeasures), Text, PainterInputs.Metrics).Sample(
            (measure, text, metrics) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var size = measure.Run(look, text);
                return IsUsable(size) && size == measure.Run(look, text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies adding text to the end of a label never makes the control narrower or shorter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLongerText_MeasuresAtLeastAsWide()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(TextMeasures), Text, Text, PainterInputs.Metrics).Sample(
            (measure, text, more, metrics) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var shorter = measure.Run(look, text);
                var longer = measure.Run(look, $"{text}{more}");
                return longer.Width >= shorter.Width && longer.Height >= shorter.Height;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any count of rows or characters measures to a finite size that is never negative, and never shrinks as the count grows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCount_MeasuresToAFiniteSizeThatGrowsWithIt()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(CountMeasures), Gen.Int[0, MostCount], Gen.Int[0, MostCount], PainterInputs.Metrics).Sample(
            (measure, first, second, metrics) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var small = measure.Run(look, Math.Min(first, second));
                var large = measure.Run(look, Math.Max(first, second));
                return IsUsable(small) && IsUsable(large) && large.Width >= small.Width && large.Height >= small.Height;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the painters with no text to measure answer a finite size that is never negative, however motion is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLook_MeasuresTheFixedPaintersToAFiniteSize()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, PainterInputs.Metrics).Sample(
            (holdStill, metrics) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, holdStill);
                return IsUsable(BusyPainter.Measure(look))
                    && IsUsable(FeedbackPainter.MeasureRing(look))
                    && IsUsable(FeedbackPainter.MeasureMeter(look))
                    && DividerPainter.Thickness(look) >= 0
                    && StepperPainter.Width(look) >= 0
                    && ExpanderPainter.Indent(look) >= 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies every measuring method refuses a missing look and says which argument was missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMeasure_RefusesAMissingLook()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(TextMeasures), Text).Sample(
            (measure, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    _ = measure.Run(null!, text);
                    return false;
                }
                catch (ArgumentNullException refusal)
                {
                    return refusal.ParamName == "look";
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether a size is something a layout can use.</summary>
    /// <param name="size">The size.</param>
    /// <returns><see langword="true"/> when both sides are finite and not negative.</returns>
    private static bool IsUsable(ControlSize size) => double.IsFinite(size.Width) && double.IsFinite(size.Height) && size.Width >= 0 && size.Height >= 0;

    /// <summary>One painter's way of measuring a text.</summary>
    /// <param name="Name">What is measured, shown when a case fails.</param>
    /// <param name="Run">Measures the text on a look.</param>
    private sealed record TextMeasure(string Name, Func<ControlLook, string, ControlSize> Run);

    /// <summary>One painter's way of measuring a count.</summary>
    /// <param name="Name">What is measured, shown when a case fails.</param>
    /// <param name="Run">Measures the count on a look.</param>
    private sealed record CountMeasure(string Name, Func<ControlLook, int, ControlSize> Run);
}
