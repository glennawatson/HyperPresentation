// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// A picture decoder that gives two pictures for each packet, as a decoder does when it releases reordered pictures together.
/// The second is blank and shown a moment after the first.
/// </summary>
/// <param name="inner">The decoder that makes the first picture.</param>
[DebuggerDisplay("FakeBurstVideoDecoder: {Width}x{Height}")]
internal sealed class FakeBurstVideoDecoder(VideoDecoder inner) : VideoDecoder(inner.Width, inner.Height)
{
    /// <summary>The seconds after the first picture that the second is shown.</summary>
    private const double Gap = 0.001;

    /// <inheritdoc/>
    public override void Decode(MediaPacket packet, List<VideoFrame> output)
    {
        var first = output.Count;
        inner.Decode(packet, output);
        if (output.Count > first)
        {
            output.Add(new(Width, Height, output[first].Time + Gap));
        }
    }

    /// <inheritdoc/>
    public override void Flush(List<VideoFrame> output) => inner.Flush(output);

    /// <inheritdoc/>
    public override void Reset() => inner.Reset();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }
    }
}
