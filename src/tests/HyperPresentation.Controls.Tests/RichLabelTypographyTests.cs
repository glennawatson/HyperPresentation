// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a rich label takes the same typography and highlights a block list does: face, size, spacing, line width, colours and marked runs.</summary>
public sealed class RichLabelTypographyTests
{
    /// <summary>The width of the window.</summary>
    private const int Width = 640;

    /// <summary>The height of the window.</summary>
    private const int Height = 320;

    /// <summary>A text size the typography asks for.</summary>
    private const double Large = 28;

    /// <summary>The most characters a line holds in the narrow typography.</summary>
    private const int Few = 12;

    /// <summary>The longest text generated.</summary>
    private const int LongestText = 60;

    /// <summary>A background colour the typography asks for.</summary>
    private const uint Cream = 0xFFF5EDDC;

    /// <summary>A text colour the typography asks for.</summary>
    private const uint Brown = 0xFF3B2A1A;

    /// <summary>Text with a strong run and a link, so words start after marks.</summary>
    private const string Marked = "**ab** cd [ef](x) gh";

    /// <summary>A length that runs far past the end of the text.</summary>
    private const int PastTheEnd = 1_000;

    /// <summary>Where "ef" starts in the text without marks.</summary>
    private const int EfStart = 6;

    /// <summary>Checks the label keeps the name it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Name_IsKept()
    {
        using var label = new RichLabel { Name = "words" };

        await Assert.That(label.Name).IsEqualTo("words");
    }

    /// <summary>Checks the face, size, line spacing and line width change how the words are placed, and values that make no sense are put right.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typography_ChangesHowWordsArePlaced()
    {
        using var label = new RichLabel { Text = "one two three four five six seven eight nine ten" };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var look = driver.Host.Look;
        var plain = ElementRichLabels.Measure(look, label, double.PositiveInfinity);

        label.FontSize = Large;
        var larger = ElementRichLabels.Measure(look, label, double.PositiveInfinity);
        label.FontSize = double.NaN;
        var size = label.FontSize;
        label.LineSpacing = double.NaN;
        var spacing = label.LineSpacing;
        label.LineSpacing = 1 + 1;
        var open = ElementRichLabels.Measure(look, label, Width);
        label.LineSpacing = 1;
        label.FontFamily = TextFamily.Mono;
        var placed = ElementRichLabels.Wrap(look, label, double.PositiveInfinity);
        label.MaxLineChars = Few;
        var limited = ElementRichLabels.Wrap(look, label, double.PositiveInfinity).Count;
        label.MaxLineChars = AtRunTime.Value(-1);
        var unlimited = ElementRichLabels.Wrap(look, label, double.PositiveInfinity).Count;

        await Assert.That(larger.Width).IsGreaterThan(plain.Width);
        await Assert.That(larger.Height).IsGreaterThan(plain.Height);
        await Assert.That(size).IsEqualTo(0);
        await Assert.That(spacing).IsEqualTo(1);
        await Assert.That(open.Height).IsGreaterThanOrEqualTo(plain.Height);
        await Assert.That(placed.Typography.Family).IsEqualTo(TextFamily.Mono);
        await Assert.That(label.FontFamily).IsEqualTo(TextFamily.Mono);
        await Assert.That(limited).IsGreaterThan(1);
        await Assert.That(unlimited).IsEqualTo(1);
        await Assert.That(label.MaxLineChars).IsEqualTo(0);
    }

    /// <summary>Checks spacing between lines makes a wrapped label taller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LineSpacing_MakesAWrappedLabelTaller()
    {
        using var label = new RichLabel { Text = "one two three four five six seven eight nine ten", MaxLineChars = Few };
        using var driver = new ElementDriver(label, Width, Height);
        var look = driver.Host.Look;
        var tight = ElementRichLabels.Measure(look, label, Width);

        label.LineSpacing = 1 + 1;
        var loose = ElementRichLabels.Measure(look, label, Width);

        await Assert.That(loose.Height).IsGreaterThan(tight.Height);
    }

    /// <summary>Checks the paper fills the label's box, the ink colours text that is not a link, and the window's colours show when they are not asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paper_AndInk_ColourTheLabel()
    {
        using var label = new RichLabel { Text = "plain [link](x)" };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var palette = driver.Host.Look.Palette;
        driver.Paint();
        var before = driver.Frame.Pixel((int)label.Bounds.X + 1, (int)label.Bounds.Y + 1);

        label.Paper = Cream;
        label.Ink = Brown;
        driver.Paint();
        var after = driver.Frame.Pixel((int)label.Bounds.X + 1, (int)label.Bounds.Y + 1);
        var ink = Distinct(driver, (int)label.Bounds.X, (int)label.Bounds.Right, (int)label.Bounds.Y, (int)label.Bounds.Bottom);

        await Assert.That(before).IsNotEqualTo(Cream);
        await Assert.That(after).IsEqualTo(Cream);
        await Assert.That(ink).Contains(Brown);
        await Assert.That(ink).Contains(palette.Window.LinkForeground);
        await Assert.That(label.Paper).IsEqualTo(Cream);
        await Assert.That(label.Ink).IsEqualTo(Brown);
    }

    /// <summary>Checks a highlight is drawn behind the words it covers, counted in the text without marks, and runs of other blocks are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Highlights_AreDrawnBehindTheWordsTheyCover()
    {
        using var label = new RichLabel { Text = Marked };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var pieces = ElementRichLabels.Wrap(driver.Host.Look, label, label.Bounds.Width).Pieces;
        var ef = pieces.Single(static piece => piece.Start == EfStart);
        var cd = pieces.Single(static piece => piece.Start == EfStart - 1 - 1 - 1);
        var inEf = (int)(label.Bounds.X + ef.X) + 1;
        var inCd = (int)(label.Bounds.X + cd.X) + 1;
        var top = (int)label.Bounds.Y;
        var bottom = (int)label.Bounds.Bottom;
        driver.Paint();
        var plainEf = Distinct(driver, inEf, inEf + 1, top, bottom).Length;

        label.Highlights = [new(0, EfStart, 1 + 1), new(1, 0, 1 + 1 + 1)];
        driver.Paint();
        var markedEf = Distinct(driver, inEf, inEf + 1, top, bottom).Length;
        var markedCd = Distinct(driver, inCd, inCd + 1, top, bottom).Length;
        label.Highlights = null!;

        await Assert.That(markedEf).IsGreaterThan(plainEf);
        await Assert.That(markedCd).IsEqualTo(plainEf);
        await Assert.That(label.Highlights).IsEmpty();
    }

    /// <summary>Checks a highlight that runs through the spaces between words is drawn through them, and one past the text or before it covers only what there is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Highlights_RunThroughSpacesAndStopAtTheText()
    {
        using var label = new RichLabel { Text = "ab cd" };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var pieces = ElementRichLabels.Wrap(driver.Host.Look, label, label.Bounds.Width).Pieces;
        var gap = (int)(label.Bounds.X + pieces[1].X) - 1;
        var top = (int)label.Bounds.Y;
        var bottom = (int)label.Bounds.Bottom;
        driver.Paint();
        var before = Distinct(driver, gap, gap + 1, top, bottom).Length;

        label.Highlights = [new(0, 0, PastTheEnd), new(0, -1 - 1, 1 + 1)];
        driver.Paint();

        await Assert.That(Distinct(driver, gap, gap + 1, top, bottom).Length).IsGreaterThan(before);
    }

    /// <summary>Checks any text's words each start where that text is in the text without marks.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyText_PlacesEachWordWhereItIs() =>
        Gen.String[Gen.Char["ab *`[]()\\\n"], 0, LongestText].Sample(static text =>
        {
            using var label = new RichLabel { Text = text };
            using var driver = new ElementDriver(label, Width, Height);
            var plain = label.PlainText;
            return ElementRichLabels.Wrap(driver.Host.Look, label, Width).Pieces.TrueForAll(piece => string.CompareOrdinal(plain, piece.Start, piece.Text, 0, piece.Text.Length) == 0);
        });

    /// <summary>Gets the distinct colours down some columns and rows of the last frame.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="left">The first column.</param>
    /// <param name="right">The column after the last.</param>
    /// <param name="top">The first row.</param>
    /// <param name="bottom">The row after the last.</param>
    /// <returns>The colours as 0xAARRGGBB.</returns>
    private static uint[] Distinct(ElementDriver driver, int left, int right, int top, int bottom)
    {
        var colours = new HashSet<uint>();
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                _ = colours.Add(driver.Frame.Pixel(x, y));
            }
        }

        return [.. colours];
    }
}
