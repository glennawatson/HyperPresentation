// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a rich label reads its marks into runs, counts and opens its links, and keeps the lit and focused link on a run.</summary>
public sealed class RichLabelMemberTests
{
    /// <summary>The most characters of plain text the fuzz test makes.</summary>
    private const int MostCharacters = 40;

    /// <summary>The most links the fuzz test makes.</summary>
    private const int MostLinks = 5;

    /// <summary>The most places the fuzz test points at.</summary>
    private const int MostPlaces = 10;

    /// <summary>A line of text with strong text, code and one link.</summary>
    private const string Marked = "Read **this** and `that` or [the guide](docs/guide).";

    /// <summary>The target of the link in <see cref="Marked"/>.</summary>
    private const string GuideTarget = "docs/guide";

    /// <summary>The marks and characters that give text its meaning; plain text in the fuzz test has none of them.</summary>
    private const string Marks = "*`[]()\\";

    /// <summary>Verifies that a new label has no text, no runs and no links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTextAndNoLinks()
    {
        using var label = new RichLabel();

        using (Assert.Multiple())
        {
            await Assert.That(label.Text).IsEmpty();
            await Assert.That(label.PlainText).IsEmpty();
            await Assert.That(label.Runs.Length).IsEqualTo(0);
            await Assert.That(label.LinkCount).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the marks are read away, leaving the text a reader speaks, and one link is counted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_WithMarks_ReadsThemAway()
    {
        using var label = new RichLabel { Text = Marked };

        using (Assert.Multiple())
        {
            await Assert.That(label.PlainText).IsEqualTo("Read this and that or the guide.");
            await Assert.That(label.LinkCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a mark with no end is shown as written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_WithAMarkThatNeverEnds_IsShownAsWritten()
    {
        using var label = new RichLabel { Text = "Half **open" };

        await Assert.That(label.PlainText).IsEqualTo("Half **open");
    }

    /// <summary>Verifies that opening the link signals its target, and a run that is not a link signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_SignalsOnlyLinkTargets()
    {
        using var label = new RichLabel { Text = Marked };
        var seen = new List<string>();
        using var watch = label.LinkActivated.SubscribeSafe(seen.Add);

        for (var run = -1; run <= label.Runs.Length; run++)
        {
            label.Open(run);
        }

        await Assert.That(seen).IsEquivalentTo([GuideTarget]);
    }

    /// <summary>Verifies that a disabled label does not open links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_WhenDisabled_SignalsNothing()
    {
        using var label = new RichLabel { Text = Marked, IsEnabled = false };
        var signals = 0;
        using var watch = label.LinkActivated.SubscribeSafe(_ => signals++);

        for (var run = 0; run < label.Runs.Length; run++)
        {
            label.Open(run);
        }

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that new text lets go of the lit and focused links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_Changed_LetsGoOfTheLitAndFocusedLinks()
    {
        using var label = new RichLabel { Text = Marked };
        var linkRun = Array.FindIndex(label.Runs, static run => run.Kind == RichRunKind.Link);
        label.HoverLink = linkRun;
        label.FocusLink = linkRun;

        label.Text = "Plain again";

        using (Assert.Multiple())
        {
            await Assert.That(label.HoverLink).IsEqualTo(-1);
            await Assert.That(label.FocusLink).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that for any text without marks, the plain text is the text and there are no links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextWithoutMarks_IsItsOwnPlainText()
    {
        var plain = Gen.String[Gen.Char[' ', '~'].Where(static letter => !Marks.Contains(letter, StringComparison.Ordinal)), 0, MostCharacters];
        var cases = 0;
        plain.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref cases);
                using var label = new RichLabel { Text = text };
                return label.PlainText == text && label.LinkCount == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that for any number of links, each is counted, read as its words, and opens its own target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLinks_AreCountedReadAndOpened()
    {
        var word = Gen.String[Gen.Char['a', 'z'], 1, MostCharacters];
        var cases = 0;
        Gen.Select(word, word, static (words, target) => new Link(words, target)).Array[0, MostLinks].Sample(
            links =>
            {
                _ = Interlocked.Increment(ref cases);
                using var label = new RichLabel { Text = string.Join(" ", links.Select(static link => $"[{link.Words}]({link.Target})")) };
                var opened = new List<string>();
                using var watch = label.LinkActivated.SubscribeSafe(opened.Add);
                for (var run = 0; run < label.Runs.Length; run++)
                {
                    label.Open(run);
                }

                return label.LinkCount == links.Length
                    && label.PlainText == string.Join(" ", links.Select(static link => link.Words))
                    && opened.SequenceEqual(links.Select(static link => link.Target));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the lit and focused link are always a run or none, whatever number they are given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunNumber_BecomesARunOrNone()
    {
        var cases = 0;
        PropertyValues.Int.Array[0, MostPlaces].Sample(
            places =>
            {
                _ = Interlocked.Increment(ref cases);
                using var label = new RichLabel { Text = Marked };
                foreach (var place in places)
                {
                    label.HoverLink = place;
                    label.FocusLink = place;
                    var expected = place >= 0 && place < label.Runs.Length ? place : -1;
                    if (label.HoverLink != expected || label.FocusLink != expected)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that pointer and keyboard input keep the lit and focused link on a run or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheLitAndFocusedLinksOnARunOrNone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new RichLabel { Text = Marked },
            static label => label.HoverLink >= -1 && label.HoverLink < label.Runs.Length && label.FocusLink >= -1 && label.FocusLink < label.Runs.Length)).IsTrue();

    /// <summary>One link in the fuzz text.</summary>
    /// <param name="Words">The words of the link.</param>
    /// <param name="Target">Where the link goes.</param>
    private sealed record Link(string Words, string Target);
}
