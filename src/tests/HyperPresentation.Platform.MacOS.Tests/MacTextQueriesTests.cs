// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>The answers about an element's text that VoiceOver asks for by line, index and range.</summary>
public sealed class MacTextQueriesTests
{
    /// <summary>The first line of the text the first tests read, with its line feed.</summary>
    private const string FirstLine = "one\n";

    /// <summary>The second line, with its line feed.</summary>
    private const string SecondLine = "two\n";

    /// <summary>The last line, which has no line feed.</summary>
    private const string LastLine = "three";

    /// <summary>The text of three lines the first tests read.</summary>
    private const string ThreeLines = FirstLine + SecondLine + LastLine;

    /// <summary>The length of the longest text a property is run on.</summary>
    private const int LongestText = 40;

    /// <summary>Gets the texts the properties are run on: a few letters and line feeds, so lines are many and short.</summary>
    private static Gen<string> Texts { get; } = Gen.String[Gen.Char["ab\n"], 0, LongestText];

    /// <summary>Verifies the line of a character is the number of line feeds before it, and that an index past the end is on the last line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LineForIndex_CountsTheLineFeedsBefore()
    {
        var secondStart = FirstLine.Length;

        await Assert.That(MacTextQueries.LineForIndex(ThreeLines, 0)).IsEqualTo(0);
        await Assert.That(MacTextQueries.LineForIndex(ThreeLines, secondStart - 1)).IsEqualTo(0);
        await Assert.That(MacTextQueries.LineForIndex(ThreeLines, secondStart)).IsEqualTo(1);
        await Assert.That(MacTextQueries.LineForIndex(ThreeLines, ThreeLines.Length + 1)).IsEqualTo(ThreeLines.Count(static character => character == '\n'));
        await Assert.That(MacTextQueries.LineForIndex(ThreeLines, -1)).IsEqualTo(0);
    }

    /// <summary>Verifies a line's range includes its line feed, and a line the text lacks has no range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RangeForLine_IncludesTheLineFeed()
    {
        CocoaRange first = new(0, (ulong)FirstLine.Length);
        CocoaRange second = new((ulong)FirstLine.Length, (ulong)SecondLine.Length);
        CocoaRange last = new((ulong)(FirstLine.Length + SecondLine.Length), (ulong)LastLine.Length);

        await Assert.That(MacTextQueries.RangeForLine(ThreeLines, 0)).IsEqualTo(first);
        await Assert.That(MacTextQueries.RangeForLine(ThreeLines, 1)).IsEqualTo(second);
        await Assert.That(MacTextQueries.RangeForLine(ThreeLines, 1 + 1)).IsEqualTo(last);
        await Assert.That(MacTextQueries.RangeForLine(ThreeLines, 1 + 1 + 1)).IsEqualTo(CocoaRange.None);
        await Assert.That(MacTextQueries.RangeForLine(ThreeLines, -1)).IsEqualTo(CocoaRange.None);
    }

    /// <summary>Verifies a range gives its characters, and a range outside the text gives none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StringForRange_GivesTheCharactersOrNothing()
    {
        CocoaRange second = new((ulong)FirstLine.Length, (ulong)(SecondLine.Length - 1));
        CocoaRange end = new((ulong)ThreeLines.Length, 0);
        CocoaRange past = new((ulong)FirstLine.Length, (ulong)ThreeLines.Length);

        await Assert.That(MacTextQueries.StringForRange(ThreeLines, second)).IsEqualTo("two");
        await Assert.That(MacTextQueries.StringForRange(ThreeLines, end)).IsEqualTo(string.Empty);
        await Assert.That(MacTextQueries.StringForRange(ThreeLines, past)).IsNull();
        await Assert.That(MacTextQueries.StringForRange(ThreeLines, CocoaRange.None)).IsNull();
    }

    /// <summary>Verifies the visible range is all the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisibleRange_IsAllTheText()
    {
        CocoaRange all = new(0, (ulong)ThreeLines.Length);

        await Assert.That(MacTextQueries.VisibleRange(ThreeLines)).IsEqualTo(all);
    }

    /// <summary>Verifies the selected range is the selection, else an empty range at the caret, else an empty range at the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedRange_IsTheSelectionTheCaretOrTheStart()
    {
        var start = FirstLine.Length;
        var end = start + SecondLine.Length;
        CocoaRange selection = new((ulong)start, (ulong)(end - start));
        CocoaRange caret = new((ulong)end, 0);
        CocoaRange nowhere = new(0, 0);

        await Assert.That(MacTextQueries.SelectedRange(new(ThreeLines, end, start, end))).IsEqualTo(selection);
        await Assert.That(MacTextQueries.SelectedRange(new(ThreeLines, end, -1, -1))).IsEqualTo(caret);
        await Assert.That(MacTextQueries.SelectedRange(AccessibleText.Plain(ThreeLines))).IsEqualTo(nowhere);
    }

    /// <summary>Verifies missing text is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingText_IsRefused()
    {
        await Assert.That(static () => MacTextQueries.LineForIndex(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => MacTextQueries.RangeForLine(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => MacTextQueries.StringForRange(null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => MacTextQueries.VisibleRange(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => MacTextQueries.SelectedRange(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies, for any text, that the lines are consecutive and together are the whole text, and that every character is on the line that holds it.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyText_IsCoveredByItsLines() =>
        Texts.Sample(
            static text =>
            {
                var next = 0UL;
                var lines = MacTextQueries.LineForIndex(text, text.Length) + 1;
                for (var line = 0L; line < lines; line++)
                {
                    var range = MacTextQueries.RangeForLine(text, line);
                    if (range.Location != next || MacTextQueries.RangeForLine(text, lines) != CocoaRange.None)
                    {
                        return false;
                    }

                    for (var index = range.Location; index < range.Location + range.Length; index++)
                    {
                        if (MacTextQueries.LineForIndex(text, (long)index) != line)
                        {
                            return false;
                        }
                    }

                    next = range.Location + range.Length;
                }

                return next == (ulong)text.Length;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies, for any range, that it gives its characters exactly when it lies inside the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRange_GivesItsCharactersOnlyInsideTheText() =>
        Gen.Select(Texts, Gen.ULong[0, LongestText + LongestText], Gen.ULong[0, LongestText + LongestText]).Sample(
            static (text, location, length) =>
            {
                var inside = location + length <= (ulong)text.Length;
                var characters = MacTextQueries.StringForRange(text, new(location, length));
                return inside ? characters == text.Substring((int)location, (int)length) : characters is null;
            },
            iter: FuzzCounts.Iterations);
}
