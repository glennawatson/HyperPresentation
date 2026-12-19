// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that labels and tool tips break long text into lines, show it as it is, and cost nothing to draw again.</summary>
public sealed class WrappingTextTests
{
    /// <summary>The window's width.</summary>
    private const int ViewWidth = 400;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 300;

    /// <summary>The characters a short line holds.</summary>
    private const int ShortLine = 12;

    /// <summary>The frames drawn to see whether drawing allocates.</summary>
    private const int Frames = 50;

    /// <summary>The most words the property test writes.</summary>
    private const int MostWords = 30;

    /// <summary>The narrowest window the property test lays out.</summary>
    private const int Narrowest = 60;

    /// <summary>A text too long for one line of the window.</summary>
    private const string Long = "Annotations and form entries you have not saved will be lost. Choose Cancel, then save to keep them.";

    /// <summary>Verifies that a label that wraps is taller than one line and stays inside the window, and one that does not keeps one line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_ThatWraps_TakesMoreLinesInsideTheWindow()
    {
        var plain = new Label { Text = Long };
        var wrapping = new Label { Text = Long, Wraps = true };
        var column = new Column();
        column.Add(plain);
        column.Add(wrapping);
        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);

        driver.Paint();

        await Assert.That(wrapping.Bounds.Height).IsGreaterThan(plain.Bounds.Height);
        await Assert.That(wrapping.Bounds.Right).IsLessThanOrEqualTo(ViewWidth);
        await Assert.That(string.Join(' ', wrapping.Wrapping.Wrapped.Lines)).IsEqualTo(Long);
    }

    /// <summary>Verifies that the most characters a line may hold makes shorter lines, and a number below 0 is no limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLineChars_MakesShorterLines()
    {
        var label = new Label { Text = Long, Wraps = true };
        var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);
        driver.Paint();
        var full = label.Wrapping.Wrapped.Lines.Length;

        label.MaxLineChars = ShortLine;
        driver.Paint();
        var limited = label.Wrapping.Wrapped.Lines;

        await Assert.That(limited.Length).IsGreaterThan(full);
        await Assert.That(limited.Max(static line => line.Length)).IsLessThanOrEqualTo(ShortLine);
    }

    /// <summary>Verifies that a number of characters below 0 is taken as no limit.</summary>
    /// <param name="most">The characters asked for.</param>
    /// <param name="kept">The characters kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, 0)]
    [Arguments(0, 0)]
    [Arguments(ShortLine, ShortLine)]
    public async Task MaxLineChars_TakesNoNumberBelowZero(int most, int kept)
    {
        var label = new Label { MaxLineChars = most };

        await Assert.That(label.MaxLineChars).IsEqualTo(kept);
    }

    /// <summary>Verifies that a label breaks at the text's own line ends, and shows marks as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_ShowsTheTextAsItIs_AndKeepsItsLineEnds()
    {
        var label = new Label { Text = "**Not bold**\n[Not a link](target)", Wraps = true };
        using var driver = new ElementDriver(label, ViewWidth, ViewHeight);

        driver.Paint();

        await Assert.That(label.Wrapping.Wrapped.Lines).IsEquivalentTo(["**Not bold**", "[Not a link](target)"]);
    }

    /// <summary>Verifies that a long tool tip is broken into lines that are easy to follow and fit the window, and a short one keeps one.</summary>
    /// <param name="tip">The tip.</param>
    /// <param name="one">Whether it fits on one line.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Long, false)]
    [Arguments("Save", true)]
    public async Task ToolTip_BreaksOnlyWhenItIsLong(string tip, bool one)
    {
        var button = new Button { Text = "B", ToolTip = tip };
        using var driver = new ElementDriver(button, ViewWidth, ViewHeight);
        driver.Host.Hovered = button;
        driver.Host.ToolTipShown = true;

        driver.Paint();
        var lines = driver.Host.TipWrapping.Wrapped.Lines;

        await Assert.That(lines.Length == 1).IsEqualTo(one);
        await Assert.That(string.Join(' ', lines)).IsEqualTo(tip);
        await Assert.That(lines.Max(static line => line.Length)).IsLessThanOrEqualTo(ElementWrapping.TipLineChars);
        await Assert.That(driver.Host.TipWrapping.Widest).IsLessThan(ViewWidth);
    }

    /// <summary>Verifies that drawing the same wrapped text again breaks no line again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawingAgain_KeepsTheLines()
    {
        var label = new Label { Text = Long, Wraps = true, ToolTip = Long };
        var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);
        driver.Host.Hovered = label;
        driver.Host.ToolTipShown = true;
        driver.Paint();
        var lines = label.Wrapping.Wrapped;
        var tip = driver.Host.TipWrapping.Wrapped;

        for (var i = 0; i < Frames; i++)
        {
            driver.Paint();
        }

        await Assert.That(label.Wrapping.Wrapped).IsSameReferenceAs(lines);
        await Assert.That(driver.Host.TipWrapping.Wrapped).IsSameReferenceAs(tip);
    }

    /// <summary>Verifies that no word is lost at any width, whatever the words.</summary>
    [Test]
    public void Wrapping_KeepsEveryWord() =>
        Gen.Select(Gen.String[Gen.Char['a', 'z'], 1, ShortLine].Array[1, MostWords], Gen.Int[Narrowest, ViewWidth]).Sample(static (words, width) =>
        {
            var text = string.Join(' ', words);
            var label = new Label { Text = text, Wraps = true };
            using var driver = new ElementDriver(label, width, ViewHeight);
            driver.Paint();
            return string.Join(' ', label.Wrapping.Wrapped.Lines) == text;
        });
}
