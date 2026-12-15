// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>
/// Checks the text a screen reader walks through, by character, word, sentence and line, against the rules every walk must keep:
/// a span holds the place asked about, spans tile the text without gaps or overlaps, and lines match a plain split at line feeds.
/// </summary>
public sealed class TextNavigationFuzzTests
{
    /// <summary>The longest text generated.</summary>
    private const int LongestText = 60;

    /// <summary>How far past either end of the text a place can be.</summary>
    private const int Outside = 2;

    /// <summary>The most steps a move is asked for, either way.</summary>
    private const int MostSteps = 8;

    /// <summary>The characters text is mostly made of: the ones the walks treat specially, and plain letters.</summary>
    private const string Alphabet = "ab cd\n.!?…。'’\"_9)é 𐀀";

    /// <summary>Gets text: mostly from <see cref="Alphabet"/>, sometimes any character, lone surrogates included.</summary>
    private static Gen<string> Text { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.String[Gen.Char[Alphabet], 0, LongestText]),
        (FuzzCounts.Rare, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, LongestText]));

    /// <summary>Gets text with a place in it, mostly inside, sometimes at or past either end.</summary>
    private static Gen<(string Text, int Offset)> Places { get; } = Text.SelectMany(static text => Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, Math.Max(0, text.Length - 1)]),
        (FuzzCounts.Rare, Gen.Int[-Outside, text.Length + Outside])).Select(offset => (text, offset)));

    /// <summary>Verifies that the span at a place inside the text holds that place, and a place outside gives the empty end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task At_HoldsThePlaceOrGivesTheEnd()
    {
        var checkedCases = 0;
        Gen.Select(Places, Gen.Enum<TextGranularity>()).Sample(
            (place, granularity) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var (text, offset) = place;
                var span = TextBoundaries.At(text, offset, granularity);
                return offset < 0 || offset >= text.Length
                    ? span == new TextSpan(text.Length, text.Length)
                    : span.Start <= offset && offset < span.End && span.End <= text.Length;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that walking from the start, each span begins where the last ended and holds only places whose span it is, so the spans tile the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task At_SpansTileTheText()
    {
        var checkedCases = 0;
        Gen.Select(Text, Gen.Enum<TextGranularity>()).Sample(
            (text, granularity) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var position = 0;
                while (position < text.Length)
                {
                    var span = TextBoundaries.At(text, position, granularity);
                    if (span.Start != position || span.End <= position)
                    {
                        return false;
                    }

                    // Every place inside the span is in that span, not one of its own.
                    for (var inside = span.Start + 1; inside < span.End; inside++)
                    {
                        if (TextBoundaries.At(text, inside, granularity) != span)
                        {
                            return false;
                        }
                    }

                    position = span.End;
                }

                return position == text.Length;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a line runs from after the line feed before the place to the line feed after it, which it includes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task At_LinesMatchASplitAtLineFeeds()
    {
        var checkedCases = 0;
        Places.Where(static place => place.Offset >= 0 && place.Offset < place.Text.Length).Sample(
            (text, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var start = offset;
                while (start > 0 && text[start - 1] != '\n')
                {
                    start--;
                }

                var end = offset;
                while (end < text.Length && text[end] != '\n')
                {
                    end++;
                }

                var expected = new TextSpan(start, Math.Min(text.Length, end + 1));
                return TextBoundaries.At(text, offset, TextGranularity.Line) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the span after a place starts where the span at it ends, and the span before it ends where it starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BeforeAndAfter_MeetTheSpanAtThePlace()
    {
        var checkedCases = 0;
        Gen.Select(Places, Gen.Enum<TextGranularity>()).Sample(
            (place, granularity) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var (text, offset) = place;
                var current = TextBoundaries.At(text, Math.Clamp(offset, 0, Math.Max(0, text.Length - 1)), granularity);
                var before = TextBoundaries.Before(text, offset, granularity);
                var after = TextBoundaries.After(text, offset, granularity);
                var beforeMeets = current.Start <= 0 ? before == new TextSpan(0, 0) : before.End == current.Start;
                var afterMeets = current.End >= text.Length ? after == new TextSpan(text.Length, text.Length) : after.Start == current.End;
                return beforeMeets && afterMeets;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a character never splits a surrogate pair, and the whole document is always the whole text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Expand_KeepsPairsWholeAndDocumentsEntire()
    {
        var checkedCases = 0;
        Places.Sample(
            (text, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var character = TextRanges.Expand(text, offset, TextRangeUnit.Character);
                var document = TextRanges.Expand(text, offset, TextRangeUnit.Document);
                var splitsPair = character.Start > 0 && character.Start < text.Length
                    && char.IsHighSurrogate(text[character.Start - 1]) && char.IsLowSurrogate(text[character.Start]);
                return !splitsPair && character.Start <= character.End && character.End <= text.Length && document == new TextSpan(0, text.Length);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that a move reports no more steps than asked, in the direction asked, and lands on a whole unit inside the text;
    /// and that moving an end point keeps the range in order.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Move_StaysInsideAndInOrder()
    {
        var checkedCases = 0;
        Gen.Select(Places, Gen.Enum<TextRangeUnit>(), Gen.Int[-MostSteps, MostSteps], Gen.Bool).Sample(
            (place, unit, count, moveEnd) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var (text, offset) = place;
                var start = Math.Clamp(offset, 0, text.Length);
                var range = new TextSpan(start, start);
                var moved = TextRanges.Move(text, range, unit, count);
                var endpoint = TextRanges.MoveEndpoint(text, range, moveEnd, unit, count);
                var stepsFit = Math.Abs(moved.Moved) <= Math.Abs(count) && (moved.Moved == 0 || Math.Sign(moved.Moved) == Math.Sign(count));
                var landed = moved.Range.Start <= moved.Range.End && moved.Range.End <= text.Length;
                var ordered = endpoint.Range.Start <= endpoint.Range.End && endpoint.Range.Start >= 0 && endpoint.Range.End <= text.Length;
                var endpointFits = Math.Abs(endpoint.Moved) <= Math.Abs(count);
                return stepsFit && landed && ordered && endpointFits;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
