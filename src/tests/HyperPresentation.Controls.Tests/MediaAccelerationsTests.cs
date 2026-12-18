// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how <see cref="MediaAccelerations"/> turns what the user asked for, the system and the window into a decoder and a mode.</summary>
public sealed class MediaAccelerationsTests
{
    /// <summary>Verifies that the reason for falling back to the managed decoder is never empty, even when the system gave none.</summary>
    /// <param name="silent">Whether the platform gives no reason of its own.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Choose_Gpu_WithoutHardware_ReasonIsNeverEmpty(bool silent)
    {
        var platform = new FakeMediaPlatform(false, null) { IsSilent = silent };

        var choice = MediaAccelerations.Choose(MediaFiles.MotionJpegTrack(0), platform, Acceleration.Gpu, true);
        choice.Decoder?.Dispose();

        await Assert.That(choice.Mode).IsEqualTo(Acceleration.Cpu);
        await Assert.That(choice.Reason).IsNotEmpty();
    }

    /// <summary>Verifies that a missing platform is refused whichever acceleration is asked for.</summary>
    /// <param name="requested">The acceleration asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Acceleration.Auto)]
    [Arguments(Acceleration.Cpu)]
    [Arguments(Acceleration.Gpu)]
    public async Task Choose_WithoutAPlatform_Throws(Acceleration requested)
    {
        var track = MediaFiles.MotionJpegTrack(0);

        await Assert.That(() => MediaAccelerations.Choose(track, null!, requested, true)).Throws<ArgumentNullException>();
    }
}
