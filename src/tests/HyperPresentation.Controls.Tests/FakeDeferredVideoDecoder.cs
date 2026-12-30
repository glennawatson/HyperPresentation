// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// A video decoder the player waits on, as it waits on one whose pictures arrive later. It decodes with a real decoder and counts
/// the waits, and can hand a picture over as ready pixels.
/// </summary>
/// <param name="inner">The decoder that decodes.</param>
/// <param name="givesPixels">Whether a picture is handed over as ready pixels, and otherwise left for the player to convert.</param>
/// <remarks>It derives from <see cref="VideoDecoder"/> because HyperCodecs makes that class what a player decodes with.</remarks>
[DebuggerDisplay("FakeDeferredVideoDecoder: {ReadyWaits} waits")]
internal sealed class FakeDeferredVideoDecoder(VideoDecoder inner, bool givesPixels) : VideoDecoder(inner.Width, inner.Height), IDeferredVideoDecoder
{
    /// <summary>The value every byte of a picture handed over as pixels has.</summary>
    internal const byte PixelValue = 0x5A;

    /// <summary>Gets the times the player waited before a packet.</summary>
    internal int ReadyWaits { get; private set; }

    /// <summary>Gets the times the player waited for the last pictures.</summary>
    internal int FinishedWaits { get; private set; }

    /// <summary>Gets the pictures the player asked for as pixels.</summary>
    internal int Asked { get; private set; }

    /// <inheritdoc/>
    public ValueTask WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        ReadyWaits++;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask WaitUntilFinishedAsync(CancellationToken cancellationToken)
    {
        FinishedWaits++;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public bool TryCopyPicture(VideoFrame picture, Span<byte> pixels)
    {
        Asked++;
        if (givesPixels)
        {
            pixels.Fill(PixelValue);
        }

        return givesPixels;
    }

    /// <inheritdoc/>
    public override void Decode(MediaPacket packet, List<VideoFrame> output) => inner.Decode(packet, output);

    /// <inheritdoc/>
    public override void Flush(List<VideoFrame> output) => inner.Flush(output);

    /// <inheritdoc/>
    public override void Reset() => inner.Reset();

    /// <inheritdoc/>
    public override void Recycle(VideoFrame frame) => inner.Recycle(frame);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing) => inner.Dispose();
}
