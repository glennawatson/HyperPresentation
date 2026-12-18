// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the rules every glyph matcher keeps through its interface: moving it to an array changes nothing else, and moving it twice is the same as moving it once.</summary>
public sealed class IGlyphMatcherFuzzTests
{
    /// <summary>Verifies moving a matcher of any kind leaves the original alone, and moving it twice gives the same matcher as moving it once to the last place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task At_MovesOnlyTheArrayOffset_ForEveryKindOfMatcher()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (classes, baseOffset, first, second) =>
            {
                _ = cases.Add();
                return MovesCleanly(new ClassMatcher(classes, first), first, second)
                    && MovesCleanly(new CoverageMatcher(baseOffset, first), first, second)
                    && MovesCleanly(new GlyphIdMatcher(first), first, second);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Moves a matcher twice through its interface and checks the rules.</summary>
    /// <typeparam name="TMatcher">The kind of matcher.</typeparam>
    /// <param name="matcher">The matcher.</param>
    /// <param name="first">The first array offset.</param>
    /// <param name="second">The second array offset.</param>
    /// <returns><see langword="true"/> when the rules hold.</returns>
    private static bool MovesCleanly<TMatcher>(TMatcher matcher, int first, int second)
        where TMatcher : struct, IGlyphMatcher<TMatcher>
    {
        var original = matcher;
        var movedTwice = matcher.At(first).At(second);
        return EqualityComparer<TMatcher>.Default.Equals(matcher, original)
            && EqualityComparer<TMatcher>.Default.Equals(movedTwice, matcher.At(second))
            && EqualityComparer<TMatcher>.Default.Equals(matcher.At(first), matcher.At(first));
    }
}
