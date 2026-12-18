// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks the length and emptiness of a stretch of text.</summary>
public sealed class TextSpanTests
{
    /// <summary>The lower offset in the example spans.</summary>
    private const int Low = 4;

    /// <summary>The higher offset in the example spans.</summary>
    private const int High = 9;

    /// <summary>The largest offset the property tests draw, small enough that an end minus a start cannot overflow.</summary>
    private const int Most = 1_000_000;

    /// <summary>Gets an offset in the range the property tests use.</summary>
    private static Gen<int> Offsets { get; } = Gen.Int[-Most, Most];

    /// <summary>Verifies that the length is the end minus the start, and a span with characters is not empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Length_IsTheEndMinusTheStart()
    {
        var span = new TextSpan(Low, High);

        using (Assert.Multiple())
        {
            await Assert.That(span.Length).IsEqualTo(High - Low);
            await Assert.That(span.IsEmpty).IsFalse();
        }
    }

    /// <summary>Verifies that a span that ends where it starts, or before, is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsEmpty_EndAtOrBeforeTheStart_IsTrue()
    {
        var same = new TextSpan(Low, Low);
        var backwards = new TextSpan(High, Low);

        using (Assert.Multiple())
        {
            await Assert.That(same.IsEmpty).IsTrue();
            await Assert.That(same.Length).IsEqualTo(0);
            await Assert.That(backwards.IsEmpty).IsTrue();
            await Assert.That(backwards.Length).IsEqualTo(Low - High);
        }
    }

    /// <summary>Verifies that two spans with the same offsets are equal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_SameOffsets_IsEqual()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new TextSpan(Low, High)).IsEqualTo(new(Low, High));
            await Assert.That(new TextSpan(Low, High)).IsNotEqualTo(new(Low, High + 1));
        }
    }

    /// <summary>Verifies that a span is empty exactly when its end is not past its start, for any offsets in range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsEmpty_AnyOffsets_MatchesTheOrderOfTheEnds()
    {
        var checkedCases = 0;
        Gen.Select(Offsets, Offsets).Sample(
            (start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var span = new TextSpan(start, end);
                return span.Length == end - start && span.IsEmpty == (end <= start);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that no member throws for any offsets at all, including the ends of the integer range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOffsets_NeverThrow()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            (start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var span = new TextSpan(start, end);
                _ = span.Length;
                _ = span.IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
