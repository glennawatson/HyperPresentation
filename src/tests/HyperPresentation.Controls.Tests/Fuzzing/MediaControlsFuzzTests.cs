// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that the media controls keep the last gain and loop they were set to, whatever the numbers.</summary>
public sealed class MediaControlsFuzzTests
{
    /// <summary>Verifies that the gain and loop read back as last set, and that a new set of controls is at full gain and not looping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGainAndLoop_ReadBackAsLastSet()
    {
        var fresh = new MediaControls();
        var checkedCases = 0;
        Gen.Select(FuzzValues.Float.Array[1, 5], Gen.Bool.Array[1, 5]).Sample(
            (gains, loops) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var controls = new MediaControls();
                foreach (var gain in gains)
                {
                    controls.SetGain(gain);
                }

                foreach (var loop in loops)
                {
                    controls.SetLoop(loop);
                }

                return FuzzNumbers.Same(controls.Gain, gains[^1]) && controls.Loop == loops[^1];
            },
            iter: FuzzCounts.Iterations);

        using (Assert.Multiple())
        {
            await Assert.That(checkedCases).IsGreaterThan(0);
            await Assert.That(fresh.Gain).IsEqualTo(1F);
            await Assert.That(fresh.Loop).IsFalse();
        }
    }
}
