// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks nothing in a media bar moves while its position changes, for any duration and any positions.</summary>
public sealed class MediaBarLayoutFuzzTests
{
    /// <summary>The width of the viewport, enough for the longest time.</summary>
    private const int Width = 900;

    /// <summary>The height of the viewport.</summary>
    private const int Height = 80;

    /// <summary>The most seconds of a media: a little over 111 hours.</summary>
    private const int MostSeconds = 400_000;

    /// <summary>The most positions one run tries.</summary>
    private const int MostPositions = 12;

    /// <summary>The index of the seek bar among the bar's children.</summary>
    private const int SeekChild = 1;

    /// <summary>The index of the time among the bar's children.</summary>
    private const int TimeChild = 2;

    /// <summary>Verifies the seek bar and the time keep their boxes through any positions of any duration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPositions_LeaveTheBoxesWhereTheyAre()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSeconds], Gen.Double.Unit.Array[1, MostPositions]).Sample(
            (seconds, shares) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(seconds) };
                using var driver = new ElementDriver(bar, Width, Height, new ProportionalDigitTextPainter());
                var time = bar.Children[TimeChild];
                var seek = bar.Children[SeekChild];
                var timeBox = time.Bounds;
                var seekBox = seek.Bounds;
                foreach (var share in shares)
                {
                    bar.Position = TimeSpan.FromSeconds(seconds * share);
                    driver.Layout();
                    if (time.Bounds != timeBox || seek.Bounds != seekBox)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
