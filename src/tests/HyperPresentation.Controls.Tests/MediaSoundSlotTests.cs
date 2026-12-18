// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that <see cref="MediaSoundSlot"/> holds the samples it was given and scales them by a gain.</summary>
public sealed class MediaSoundSlotTests
{
    /// <summary>The most samples a fuzzed slot holds.</summary>
    private const int MostSamples = 300;

    /// <summary>The time of the second fill, in seconds.</summary>
    private const double Later = 2;

    /// <summary>A gain that quietens the sound.</summary>
    private const float Quieter = 0.25F;

    /// <summary>How far a scaled sample may be from the exact product.</summary>
    private const float Tolerance = 0.001F;

    /// <summary>Verifies that a slot grows to hold more samples than it had room for, and keeps what it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fill_GrowsToHoldTheSamples()
    {
        var slot = new MediaSoundSlot();
        float[] first = [1, 2, 3];
        var second = new float[MostSamples];
        second.AsSpan().Fill(1);

        slot.Fill(first, 1);
        slot.Fill(second, Later);

        await Assert.That(slot.Count).IsEqualTo(MostSamples);
        await Assert.That(slot.Time).IsEqualTo(Later);
        await Assert.That(slot.Samples.ToArray()).IsEquivalentTo(second);
    }

    /// <summary>Verifies that a gain of 1 or more leaves the samples, and a gain of 0 or less silences them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scale_FullAndNoGain_LeaveOrSilence()
    {
        var slot = new MediaSoundSlot();
        slot.Fill([1, 1, 1], 0);

        slot.Scale(1);
        float[] full = [.. slot.Samples];
        slot.Scale(0);

        await Assert.That(full).IsEquivalentTo([1F, 1F, 1F]);
        await Assert.That(slot.Samples.ToArray()).IsEquivalentTo([0F, 0F, 0F]);
    }

    /// <summary>Verifies that any gain between 0 and 1 scales every sample, whatever the number of samples is next to the width of a vector.</summary>
    [Test]
    public void Scale_AnyGain_ScalesEverySample() =>
        Gen.Int[0, MostSamples].Sample(
            static count =>
            {
                var slot = new MediaSoundSlot();
                var samples = new float[count];
                for (var index = 0; index < samples.Length; index++)
                {
                    samples[index] = index + 1;
                }

                slot.Fill(samples, 0);
                slot.Scale(Quieter);
                var held = slot.Samples;
                for (var index = 0; index < samples.Length; index++)
                {
                    if (MathF.Abs(held[index] - (samples[index] * Quieter)) > Tolerance)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);
}
