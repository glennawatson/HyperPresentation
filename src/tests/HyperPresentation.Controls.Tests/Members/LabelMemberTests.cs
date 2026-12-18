// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a label keeps its text, width template and kind, and is wide enough for the widest text of its template.</summary>
public sealed class LabelMemberTests
{
    /// <summary>The window's width.</summary>
    private const int ViewWidth = 500;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 100;

    /// <summary>The longest text the fuzz test makes.</summary>
    private const int LongestText = 30;

    /// <summary>A template as wide as a time of day.</summary>
    private const string ClockTemplate = "00:00:00";

    /// <summary>Verifies that a new label has no text, no template, and the kind for body text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTextAndNoTemplate()
    {
        using var label = new Label();

        using (Assert.Multiple())
        {
            await Assert.That(label.Text).IsEmpty();
            await Assert.That(label.WidthTemplate).IsEmpty();
            await Assert.That(label.Kind).IsEqualTo(default(LabelKind));
        }
    }

    /// <summary>Verifies that missing text and a missing template become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextAndTemplate_NullBecomesEmpty()
    {
        using var label = new Label { Text = "Clock", WidthTemplate = ClockTemplate };

        label.Text = null!;
        label.WidthTemplate = null!;

        using (Assert.Multiple())
        {
            await Assert.That(label.Text).IsEmpty();
            await Assert.That(label.WidthTemplate).IsEmpty();
        }
    }

    /// <summary>Verifies that a label with a width template keeps one width as its text changes length.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_WithATemplate_KeepsOneWidthWhateverTheText()
    {
        using var column = new Column();
        var short1 = new Label { Text = "1", WidthTemplate = ClockTemplate };
        var long1 = new Label { Text = "12:34:56", WidthTemplate = ClockTemplate };
        column.Add(short1);
        column.Add(long1);

        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);

        await Assert.That(short1.ElementState.Desired.Width).IsEqualTo(long1.ElementState.Desired.Width);
    }

    /// <summary>Verifies that any text, template and kind are kept as given, with missing text becoming empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextTemplateAndKind_AreKeptAsGiven()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, FuzzInputs.Text, Gen.Enum<LabelKind>()).Sample(
            (text, template, kind) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var label = new Label { Text = text!, WidthTemplate = template!, Kind = kind };
                return label.Text == (text ?? string.Empty) && label.WidthTemplate == (template ?? string.Empty) && label.Kind == kind;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a label of any text is never narrower than its template alone would be.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsNeverNarrowerThanItsTemplate()
    {
        var cases = 0;
        Gen.String[Gen.Char['0', '9'], 1, LongestText].Sample(
            text =>
            {
                _ = Interlocked.Increment(ref cases);
                using var column = new Column();
                var plain = new Label { Text = string.Empty, WidthTemplate = "00000" };
                var templated = new Label { Text = text, WidthTemplate = "00000" };
                column.Add(plain);
                column.Add(templated);
                using var driver = new ElementDriver(column, ViewWidth, ViewHeight);
                return templated.ElementState.Desired.Width >= plain.ElementState.Desired.Width;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the label's text alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTextAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Label { Text = "Status" },
            static label => label.Text == "Status")).IsTrue();
}
