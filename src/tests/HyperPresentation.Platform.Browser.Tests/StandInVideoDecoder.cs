// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A managed decoder that stands in for a real one: it says what it was asked, and gives one picture for each packet.</summary>
/// <param name="width">The width of the pictures.</param>
/// <param name="height">The height of the pictures.</param>
/// <remarks>It derives from <see cref="VideoDecoder"/> because HyperCodecs makes that class what a player decodes with.</remarks>
internal sealed class StandInVideoDecoder(int width, int height) : VideoDecoder(width, height)
{
    /// <summary>Gets what the decoder was asked, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <inheritdoc/>
    public override void Decode(MediaPacket packet, List<VideoFrame> output)
    {
        Calls.Add("decode");
        output.Add(RentFrame(Width, Height, packet.Time));
    }

    /// <inheritdoc/>
    public override void Flush(List<VideoFrame> output) => Calls.Add("flush");

    /// <inheritdoc/>
    public override void Reset() => Calls.Add("reset");

    /// <inheritdoc/>
    public override void Recycle(VideoFrame frame)
    {
        Calls.Add("recycle");
        base.Recycle(frame);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing) => Calls.Add("dispose");
}
