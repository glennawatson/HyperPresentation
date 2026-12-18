// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks which way of decoding a video is chosen for every request, window and platform, and that the reason is given exactly when the request could not be met.</summary>
public sealed class MediaAccelerationsFuzzTests
{
    /// <summary>Gets a request that is defined, or a number that stands for none, which is treated as automatic.</summary>
    private static Gen<Acceleration> Requests { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Enum<Acceleration>()),
        (FuzzCounts.Rare, Gen.Int.Select(static number => (Acceleration)number)));

    /// <summary>Verifies the way chosen: the processor asked for or the GPU when the window and platform allow it, with a reason only when the GPU was asked for and could not be had.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Choose_AnyRequestWindowAndPlatform_ChoosesWhatCanBeHad()
    {
        var checkedCases = 0;
        Gen.Select(Requests, Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            (requested, gpuWindow, hardware, silent) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var platform = new FakeMediaPlatform(hardware, null) { IsSilent = silent };
                var choice = MediaAccelerations.Choose(MediaFiles.MotionJpegTrack(0), platform, requested, gpuWindow);
                choice.Decoder?.Dispose();
                var gpu = gpuWindow && hardware;
                var expected = requested == Acceleration.Cpu || !gpu ? Acceleration.Cpu : Acceleration.Gpu;
                return choice.Mode == expected
                    && choice.Decoder is not null
                    && (choice.Reason.Length > 0) == (requested == Acceleration.Gpu && !gpu)
                    && (requested != Acceleration.Cpu || (platform.DefaultMade == 0 && platform.HardwareMade == 0));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
