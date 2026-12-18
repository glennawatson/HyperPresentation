// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the lines a rich label wraps its text into, in any width: every word is placed once, in order, and unchanged text is not wrapped again.</summary>
public sealed class RichLinesFuzzTests
{
    /// <summary>The most pieces in a text.</summary>
    private const int MostPieces = 12;

    /// <summary>The widest width tried.</summary>
    private const double MostWidth = 400;

    /// <summary>The side of the window.</summary>
    private const int Side = 100;

    /// <summary>The pieces a text is built from: words, a long word, spaces, line breaks and nothing.</summary>
    private static readonly string[] Pieces = ["word", "a", " ", "  ", "\n", "extraordinarilylongwordwithoutanybreaks", string.Empty, "ok."];

    /// <summary>Gets plain text built from the pieces.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Pieces).Array[0, MostPieces].Select(string.Concat);

    /// <summary>Verifies the pieces hold the label's text in order apart from its line breaks, each begins where it says, lines never go back, and the count is the last line and one more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Wrap_AnyTextAndWidth_PlacesEveryWordOnceInOrder()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Double[-MostWidth, MostWidth]).Sample(
            (text, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var label = new RichLabel { Text = text };
                using var driver = new ElementDriver(label, Side, Side);
                var lines = ElementRichLabels.Wrap(driver.Host.Look, label, width);
                var plain = label.PlainText;
                var joined = string.Concat(lines.Pieces.Select(static piece => piece.Text));
                var counted = lines.Count == (lines.Pieces.Count == 0 ? 1 : lines.Pieces[^1].Line + 1) + Trailing(plain);
                return joined == plain.Replace("\n", string.Empty, StringComparison.Ordinal) && Placed(plain, lines) && counted;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies asking again for the same text and width gives the same lines, and a wider width never needs more lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Wrap_AskedAgainOrWider_KeepsOrNeedsFewerLines()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Double[0, MostWidth], Gen.Double[0, MostWidth]).Sample(
            (text, first, extra) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var label = new RichLabel { Text = text };
                using var driver = new ElementDriver(label, Side, Side);
                var look = driver.Host.Look;
                var narrow = ElementRichLabels.Wrap(look, label, first);
                var count = narrow.Count;
                var again = ElementRichLabels.Wrap(look, label, first);
                var wide = ElementRichLabels.Wrap(look, label, first + extra);
                return ReferenceEquals(narrow, again) && wide.Count <= count;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Gets how many line breaks come after the last word, which add lines that hold no piece.</summary>
    /// <param name="plain">The label's plain text.</param>
    /// <returns>The number of such lines.</returns>
    private static int Trailing(string plain)
    {
        var lastWord = plain.AsSpan().TrimEnd('\n').Length;
        return plain.Length - lastWord;
    }

    /// <summary>Checks each piece is found in the text where it starts and the lines it sits on never go back.</summary>
    /// <param name="plain">The label's plain text.</param>
    /// <param name="lines">The lines.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Placed(string plain, RichLines lines)
    {
        var line = 0;
        foreach (var piece in lines.Pieces)
        {
            var inText = piece.Start >= 0 && piece.Start + piece.Text.Length <= plain.Length && string.CompareOrdinal(plain, piece.Start, piece.Text, 0, piece.Text.Length) == 0;
            if (!inText || piece.Line < line || piece.X < 0)
            {
                return false;
            }

            line = piece.Line;
        }

        return true;
    }
}
