// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a label with a width template keeps its width as its digits change, and a label without one measures its own text.</summary>
public sealed class LabelWidthTemplateTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 200;

    /// <summary>The width of a colon or any other character that is not a digit.</summary>
    private const double OtherWidth = 4;

    /// <summary>The width of the widest digit of the test font.</summary>
    private const double WidestDigit = 7;

    /// <summary>The width of the narrowest digit of the test font.</summary>
    private const double NarrowestDigit = 3;

    /// <summary>How far apart two widths can be and still be the same.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The digits of a clock such as "0:00".</summary>
    private const int ClockDigits = 3;

    /// <summary>Verifies a template is measured with every digit as wide as the widest digit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_CountsEveryTemplateDigitAsTheWidest()
    {
        using var driver = new ElementDriver(new Label(), Side, Side, new ProportionalDigitTextPainter());

        var size = LabelPainter.Measure(driver.Host.Look, string.Empty, LabelKind.Body, "0:00");

        await Assert.That(size.Width).IsEqualTo((ClockDigits * WidestDigit) + OtherWidth);
    }

    /// <summary>Verifies a text wider than the template keeps its own width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_OfATextWiderThanTheTemplate_IsTheText()
    {
        using var driver = new ElementDriver(new Label(), Side, Side, new ProportionalDigitTextPainter());
        var look = driver.Host.Look;

        var size = LabelPainter.Measure(look, "wide words here", LabelKind.Body, "0");

        await Assert.That(size.Width).IsEqualTo(LabelPainter.Measure(look, "wide words here", LabelKind.Body).Width);
    }

    /// <summary>Verifies no template measures the text and nothing else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_WithNoTemplate_IsTheText()
    {
        using var driver = new ElementDriver(new Label(), Side, Side, new ProportionalDigitTextPainter());
        var look = driver.Host.Look;

        await Assert.That(LabelPainter.Measure(look, "1:11", LabelKind.Body, string.Empty)).IsEqualTo(LabelPainter.Measure(look, "1:11", LabelKind.Body));
        await Assert.That(LabelPainter.Measure(look, "1:11", LabelKind.Body, null!)).IsEqualTo(LabelPainter.Measure(look, "1:11", LabelKind.Body));
    }

    /// <summary>Verifies a look is needed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_WithoutALook_Refuses() =>
        await Assert.That(static () => LabelPainter.Measure(null!, "1", LabelKind.Body, "1")).Throws<ArgumentNullException>();

    /// <summary>Verifies a label with a template is as wide for the narrowest digits as for the widest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_WithATemplate_KeepsItsWidth()
    {
        using var narrow = new Label { Text = "0:00", WidthTemplate = "0:00" };
        using var wide = new Label { Text = "4:44", WidthTemplate = "0:00" };
        using var narrowDriver = new ElementDriver(narrow, Side, Side, new ProportionalDigitTextPainter());
        using var wideDriver = new ElementDriver(wide, Side, Side, new ProportionalDigitTextPainter());

        await Assert.That(narrow.ElementState.Desired.Width).IsEqualTo(wide.ElementState.Desired.Width);
        await Assert.That(narrow.ElementState.Desired.Width).IsEqualTo((ClockDigits * WidestDigit) + OtherWidth);
    }

    /// <summary>Verifies a label without a template follows its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_WithoutATemplate_FollowsItsText()
    {
        using var narrow = new Label { Text = "0:00" };
        using var wide = new Label { Text = "4:44" };
        using var narrowDriver = new ElementDriver(narrow, Side, Side, new ProportionalDigitTextPainter());
        using var wideDriver = new ElementDriver(wide, Side, Side, new ProportionalDigitTextPainter());

        await Assert.That(narrow.ElementState.Desired.Width).IsEqualTo((ClockDigits * NarrowestDigit) + OtherWidth);
        await Assert.That(wide.ElementState.Desired.Width).IsGreaterThan(narrow.ElementState.Desired.Width);
    }

    /// <summary>Verifies an empty or missing template is no template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WidthTemplate_Null_IsEmpty()
    {
        using var label = new Label { WidthTemplate = "0:00" };

        label.WidthTemplate = null!;

        await Assert.That(label.WidthTemplate).IsEmpty();
    }

    /// <summary>Verifies any texts of the same shape measure the same under a template that fits them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Measure_OfAnyDigits_UnderATemplateIsTheSame()
    {
        using var driver = new ElementDriver(new Label(), Side, Side, new ProportionalDigitTextPainter());
        var look = driver.Host.Look;
        var template = LabelPainter.Measure(look, "9:99", LabelKind.Body, "0:00").Width;
        var checkedCases = 0;
        Gen.Int[0, 9].Array[ClockDigits].Sample(
            digits =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = $"{digits[0]}:{digits[1]}{digits[2]}";
                return Math.Abs(LabelPainter.Measure(look, text, LabelKind.Body, "0:00").Width - template) < Tolerance;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
