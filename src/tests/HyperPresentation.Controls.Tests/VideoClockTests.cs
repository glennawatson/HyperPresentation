// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how <see cref="VideoClock"/> places pictures relative to the first.</summary>
public sealed class VideoClockTests
{
    /// <summary>The first picture's timestamp.</summary>
    private const double First = 2;

    /// <summary>A later picture's timestamp.</summary>
    private const double Later = 3.5;

    /// <summary>Verifies that times are measured from the first picture, and an unknown time is due at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SecondsFromStart_MeasuresFromTheFirstPicture()
    {
        var clock = new VideoClock(MediaCodec.H264);

        var first = clock.SecondsFromStart(First);
        var later = clock.SecondsFromStart(Later);
        var unknown = clock.SecondsFromStart(double.NaN);

        await Assert.That(first).IsEqualTo(0);
        await Assert.That(later).IsEqualTo(Later - First);
        await Assert.That(unknown).IsEqualTo(0);
    }
}
