// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the lines a multi-line text field wraps its text into, in any width, and that unchanged text is not wrapped again.</summary>
public sealed class TextLinesFuzzTests
{
    /// <summary>The most pieces in a text.</summary>
    private const int MostPieces = 12;

    /// <summary>The largest side of the window.</summary>
    private const int MostSide = 240;

    /// <summary>The pieces a text is built from: words, long words, spaces, line breaks, an emoji and nothing.</summary>
    private static readonly string[] Pieces = ["word", "a", " ", "\n", "\n\n", "extraordinarilylongwordwithoutanybreaks", "\U0001F600", string.Empty, "tab\t"];

    /// <summary>Gets text built from the pieces.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Pieces).Array[0, MostPieces].Select(string.Concat);

    /// <summary>Verifies the lines start at the start, in order, hold no line break, are each found in the text where they start, and number at least one for each paragraph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Lines_AnyTextAndWidth_AreOrderedPiecesOfTheText()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (text, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var field = new TextField { Kind = TextFieldKind.MultiLine, Text = text };
                using var driver = new ElementDriver(field, width, height);
                var lines = ElementTextArea.Lines(driver.Host.Look, field);
                var paragraphs = text.Count(static character => character == '\n') + 1;
                return lines.Count >= paragraphs && lines.Texts.Count == lines.Count && lines.Starts[0] == 0 && ReferenceEquals(lines.Source, field.Text) && Placed(text, lines);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies asking again for the same text and width gives the same lines without wrapping them again, and a new text gives lines for the new text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Lines_AskedAgain_AreKeptUntilTheTextChanges()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts, Gen.Int[1, MostSide]).Sample(
            (first, second, side) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var field = new TextField { Kind = TextFieldKind.MultiLine, Text = first };
                using var driver = new ElementDriver(field, side, side);
                var look = driver.Host.Look;
                var lines = ElementTextArea.Lines(look, field);
                string[] kept = [.. lines.Texts];
                var again = ElementTextArea.Lines(look, field);
                field.Text = second;
                var changed = ElementTextArea.Lines(look, field);
                return ReferenceEquals(lines, again) && kept.Length > 0 && ReferenceEquals(changed.Source, field.Text) && Placed(field.Text, changed);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Checks each line is where it starts in the text, no line crosses a line break, and lines do not overlap.</summary>
    /// <param name="text">The text.</param>
    /// <param name="lines">The lines.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Placed(string text, TextLines lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            var start = lines.Starts[i];
            var line = lines.Texts[i];
            var inText = start >= 0 && start + line.Length <= text.Length && string.CompareOrdinal(text, start, line, 0, line.Length) == 0;
            var ordered = i == 0 || lines.Starts[i - 1] + lines.Texts[i - 1].Length <= start;
            if (!inText || !ordered || line.Contains('\n'))
            {
                return false;
            }
        }

        return true;
    }
}
