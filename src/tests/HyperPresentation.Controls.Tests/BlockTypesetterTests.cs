// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks reading text is set the way its typography says: styles, spacing, column width, colours and where lines break.</summary>
public sealed class BlockTypesetterTests
{
    /// <summary>A text size the typography asks for.</summary>
    private const int AskedSize = 20;

    /// <summary>A heading level past the last.</summary>
    private const int PastTheLevels = 99;

    /// <summary>The width of a column the sample text wraps in.</summary>
    private const int NarrowColumn = 50;

    /// <summary>The most characters a line of the sample holds.</summary>
    private const int TenCharacters = 10;

    /// <summary>The widest a generated column is.</summary>
    private const int WidestColumn = 300;

    /// <summary>The longest text generated.</summary>
    private const int LongestText = 60;

    /// <summary>A colour the typography asks for.</summary>
    private const uint Asked = 0xFF336699;

    /// <summary>A line spacing and a text size too small to use.</summary>
    private const double TooSmall = 0.1;

    /// <summary>Lines spaced twice the text's height.</summary>
    private const double Double = 2;

    /// <summary>Two words that fit a line of the narrow column.</summary>
    private const string TwoWords = "aaa bbb";

    /// <summary>Text that fits a line and so is kept whole.</summary>
    private const string Whole = "kept whole";

    /// <summary>The lines of the sample text wrapped in the narrow column.</summary>
    private static readonly string[] SampleLines = [TwoWords, "ccc"];

    /// <summary>The lines of text with a blank line between.</summary>
    private static readonly string[] BrokenLines = ["a", string.Empty, "b"];

    /// <summary>The lines of text that is only a long word and a short one.</summary>
    private static readonly string[] LongLines = ["aaaaaaaaaaaa", "bb"];

    /// <summary>The line of text with nothing in it.</summary>
    private static readonly string[] EmptyLines = [string.Empty];

    /// <summary>The line of a single letter.</summary>
    private static readonly string[] OneLetter = ["a"];

    /// <summary>Checks a block's style takes the typography's face and size, and a heading is bigger and strong.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StyleOf_FollowsTheTypographyAndTheLevel()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var own = BlockTypesetter.StyleOf(look, TextTypography.Default, 0);
        var asked = BlockTypesetter.StyleOf(look, TextTypography.Default with { Size = AskedSize, Family = TextFamily.Serif }, 0);
        var heading = BlockTypesetter.StyleOf(look, TextTypography.Default, 1);
        var past = BlockTypesetter.StyleOf(look, TextTypography.Default, PastTheLevels);
        var below = BlockTypesetter.StyleOf(look, TextTypography.Default, -1 - 1);
        var tiny = BlockTypesetter.StyleOf(look, TextTypography.Default with { Size = TooSmall }, 0);

        await Assert.That(own.Size).IsEqualTo(look.Metrics.TextSize);
        await Assert.That(own.Weight).IsEqualTo(TextWeight.Normal);
        await Assert.That(asked.Size).IsEqualTo(AskedSize);
        await Assert.That(asked.Family).IsEqualTo(TextFamily.Serif);
        await Assert.That(heading.Size).IsGreaterThan(own.Size);
        await Assert.That(heading.Weight).IsEqualTo(TextWeight.Strong);
        await Assert.That(past.Weight).IsEqualTo(TextWeight.Strong);
        await Assert.That(past.Size).IsEqualTo(own.Size);
        await Assert.That(below.Weight).IsEqualTo(TextWeight.Normal);
        await Assert.That(tiny.Size).IsEqualTo(1);
    }

    /// <summary>Checks lines are never closer than the text's own height and paragraphs may have no space after them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spacing_NeverClosesUpTheText()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var style = BlockTypesetter.StyleOf(look, TextTypography.Default, 0);
        var height = look.Text.LineHeight(style);
        var tight = TextTypography.Default with { LineSpacing = TooSmall, ParagraphSpacing = -1 };
        var loose = TextTypography.Default with { LineSpacing = Double, ParagraphSpacing = 1 };

        await Assert.That(BlockTypesetter.LineStep(look, tight, style)).IsEqualTo(height);
        await Assert.That(BlockTypesetter.LineStep(look, loose, style)).IsEqualTo(height * Double);
        await Assert.That(BlockTypesetter.ParagraphGap(look, tight, style)).IsEqualTo(0);
        await Assert.That(BlockTypesetter.ParagraphGap(look, loose, style)).IsEqualTo(height);
    }

    /// <summary>Checks a column is the room there is, or as wide as the most characters allow when that is less.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColumnWidth_HoldsTheMostCharacters()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var style = BlockTypesetter.StyleOf(look, TextTypography.Default, 0);
        var limited = TextTypography.Default with { MaxLineChars = TenCharacters };
        var wide = look.Text.Measure("0", style) * TenCharacters;

        await Assert.That(BlockTypesetter.ColumnWidth(look, TextTypography.Default, WidestColumn)).IsEqualTo(WidestColumn);
        await Assert.That(BlockTypesetter.ColumnWidth(look, limited, WidestColumn)).IsEqualTo(Math.Ceiling(wide));
        await Assert.That(BlockTypesetter.ColumnWidth(look, limited, 1)).IsEqualTo(1);
        await Assert.That(BlockTypesetter.ColumnWidth(look, limited, -1)).IsEqualTo(0);
    }

    /// <summary>Checks the colours are the typography's when it asks and the content colours of the window when it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Colours_FollowTheTypographyOrTheWindow()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var asked = TextTypography.Default with { Paper = Asked, Ink = Asked + 1 };

        await Assert.That(BlockTypesetter.PaperOf(look, TextTypography.Default)).IsEqualTo(look.Palette.View.Background);
        await Assert.That(BlockTypesetter.InkOf(look, TextTypography.Default)).IsEqualTo(look.Palette.View.Foreground);
        await Assert.That(BlockTypesetter.PaperOf(look, asked)).IsEqualTo(Asked);
        await Assert.That(BlockTypesetter.InkOf(look, asked)).IsEqualTo(Asked + 1);
        await Assert.That(ColorMath.AlphaOf(BlockTypesetter.HighlightOf(look))).IsLessThan(ColorMath.AlphaOf(0xFFFFFFFF));
    }

    /// <summary>Checks text breaks at spaces to fit, starts a line at each line break, keeps a blank line and puts a long word on a line of its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrap_BreaksAtSpacesAndLineEnds()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var style = BlockTypesetter.StyleOf(look, TextTypography.Default, 0);
        var fit = BlockTypesetter.Wrap(look, $"{TwoWords} ccc", style, NarrowColumn);
        var broken = BlockTypesetter.Wrap(look, "a\n\nb", style, WidestColumn);
        var empty = BlockTypesetter.Wrap(look, string.Empty, style, WidestColumn);
        var spaced = BlockTypesetter.Wrap(look, "  a  ", style, WidestColumn);
        var lengthy = BlockTypesetter.Wrap(look, "aaaaaaaaaaaa bb", style, 1);

        await Assert.That(fit.Lines).IsEquivalentTo(SampleLines);
        await Assert.That(fit.Starts[1]).IsEqualTo(TwoWords.Length + 1);
        await Assert.That(broken.Lines).IsEquivalentTo(BrokenLines);
        await Assert.That(empty.Lines).IsEquivalentTo(EmptyLines);
        await Assert.That(spaced.Lines).IsEquivalentTo(OneLetter);
        await Assert.That(spaced.Starts[0]).IsEqualTo(1 + 1);
        await Assert.That(lengthy.Lines).IsEquivalentTo(LongLines);
        await Assert.That(ReferenceEquals(BlockTypesetter.Wrap(look, Whole, style, WidestColumn).Lines[0], Whole)).IsTrue();
        await Assert.That(static () => BlockTypesetter.Wrap(null!, "a", default, 1)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockTypesetter.Wrap(look, null!, style, 1)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks where a span of characters falls on each line, and that spans out of range or on missing lines fall nowhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SpanOnLine_FindsTheSpanOnEachLine()
    {
        var lines = new WrappedText(SampleLines, [0, TwoWords.Length + 1]);
        var first = BlockTypesetter.SpanOnLine(lines, 0, 1 + 1 + 1 + 1, 1 + 1 + 1, out var firstFrom, out var firstTo);
        var across = BlockTypesetter.SpanOnLine(lines, 1, 1 + 1 + 1 + 1 + 1 + 1 + 1, 1 + 1 + 1 + 1 + 1 + 1, out var acrossFrom, out var acrossTo);
        var before = BlockTypesetter.SpanOnLine(lines, 1, 0, 1 + 1, out _, out _);
        var empty = BlockTypesetter.SpanOnLine(lines, 0, 0, 0, out _, out _);
        var missing = BlockTypesetter.SpanOnLine(lines, 1 + 1, 0, 1, out _, out _);
        var below = BlockTypesetter.SpanOnLine(lines, -1, 0, 1, out _, out _);
        var huge = BlockTypesetter.SpanOnLine(lines, 0, 1, int.MaxValue, out var hugeFrom, out var hugeTo);
        var uneven = BlockTypesetter.SpanOnLine(new(["a", "b"], [0]), 1, 0, 1, out _, out _);

        await Assert.That(first).IsTrue();
        await Assert.That(firstFrom).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(firstTo).IsEqualTo(TwoWords.Length);
        await Assert.That(across).IsTrue();
        await Assert.That(acrossFrom).IsEqualTo(0);
        await Assert.That(acrossTo).IsEqualTo(1 + 1 + 1);
        await Assert.That(before).IsFalse();
        await Assert.That(empty).IsFalse();
        await Assert.That(missing).IsFalse();
        await Assert.That(below).IsFalse();
        await Assert.That(huge).IsTrue();
        await Assert.That(hugeFrom).IsEqualTo(1);
        await Assert.That(hugeTo).IsEqualTo(TwoWords.Length);
        await Assert.That(uneven).IsFalse();
        await Assert.That(static () => BlockTypesetter.SpanOnLine(null!, 0, 0, 1, out _, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks any text wrapped to any width keeps every word in order, and a line of several words fits.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyWrap_KeepsWordsInOrderAndWithinTheWidth() =>
        Gen.Select(Gen.String[Gen.Char["ab \n"], 0, LongestText], Gen.Int[1, WidestColumn]).Sample(static (text, width) =>
        {
            using var frame = new CpuFrame(1, 1);
            var look = TestLook.For(frame.Shapes);
            var style = BlockTypesetter.StyleOf(look, TextTypography.Default, 0);
            var wrapped = BlockTypesetter.Wrap(look, text, style, width);
            var words = text.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries);
            string[] kept = [.. wrapped.Lines.SelectMany(static line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))];
            var gap = look.Text.Measure(" ", style);
            var fits = Array.TrueForAll(wrapped.Lines, line =>
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length < 1 + 1 || parts.Sum(part => look.Text.Measure(part, style)) + (gap * (parts.Length - 1)) <= width;
            });
            return kept.SequenceEqual(words) && fits && wrapped.Lines.Length == wrapped.Starts.Length && wrapped.Lines.Length > 0;
        });
}
