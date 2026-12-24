// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A video decoder whose pictures arrive some time after the packets that hold them were given, because the system decodes them
/// on its own time, as a browser does. The player waits on it where a decoder that answers at once needs no wait, so a host
/// with one thread gets that thread back for the pictures to arrive on.
/// </summary>
public interface IDeferredVideoDecoder
{
    /// <summary>
    /// Waits until the decoder can take another packet. The first wait also learns whether the system can decode the video at
    /// all, so a decoder that cannot may decode it another way from its first packet.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when a packet may be given.</returns>
    ValueTask WaitUntilReadyAsync(CancellationToken cancellationToken);

    /// <summary>Waits, at the end of the video, for every picture still on its way, so the flush that follows gives them all.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when no picture is on its way.</returns>
    ValueTask WaitUntilFinishedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Copies a picture the decoder gave as premultiplied blue, green, red and alpha bytes, row after row with no padding, when the
    /// system already holds it that way. The player then converts nothing.
    /// </summary>
    /// <param name="picture">A picture this decoder gave.</param>
    /// <param name="pixels">Receives the picture; it holds exactly the picture's width times its height times four bytes.</param>
    /// <returns><see langword="true"/> when the picture was copied, and <see langword="false"/> when the player is to convert the picture's own planes.</returns>
    bool TryCopyPicture(VideoFrame picture, Span<byte> pixels);
}
