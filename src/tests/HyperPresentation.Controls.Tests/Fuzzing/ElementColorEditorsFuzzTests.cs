// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the share along a colour editor's bar that a pointer position stands for.</summary>
public sealed class ElementColorEditorsFuzzTests
{
    /// <summary>The largest coordinate or length tried.</summary>
    private const double Reach = 5_000;

    /// <summary>The number of halves in a whole.</summary>
    private const double Two = 2;

    /// <summary>Gets a coordinate or length.</summary>
    private static Gen<double> Lengths { get; } = Gen.Double[-Reach, Reach];

    /// <summary>Verifies that the share is from 0 to 1 whatever the position, and is 0 when the bar has no room to travel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fraction_AnyPosition_StaysFromZeroToOne()
    {
        var checkedCases = 0;
        Gen.Select(Lengths, Lengths, Lengths, Lengths).Sample(
            (position, start, length, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var share = ElementColorEditors.Fraction(position, start, length, handle);
                return share is >= 0 and <= 1 && (length - handle > 0 || FuzzNumbers.Near(share, 0));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that moving the pointer further along never lowers the share, and the handle's middle at the two ends gives 0 and 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fraction_FurtherAlong_NeverLowersTheShare()
    {
        var checkedCases = 0;
        Gen.Select(Lengths, Gen.Double[1, Reach], Gen.Double[0, 1], Gen.Double[0, Reach], Gen.Double[0, Reach]).Sample(
            (start, length, handleShare, first, extra) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var handle = length * handleShare / Two;
                var near = ElementColorEditors.Fraction(start + first, start, length, handle);
                var far = ElementColorEditors.Fraction(start + first + extra, start, length, handle);
                var atStart = ElementColorEditors.Fraction(start + (handle / Two), start, length, handle);
                var atEnd = ElementColorEditors.Fraction(start + length - (handle / Two), start, length, handle);
                return far >= near && FuzzNumbers.Near(atStart, 0) && FuzzNumbers.Near(atEnd, 1);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
