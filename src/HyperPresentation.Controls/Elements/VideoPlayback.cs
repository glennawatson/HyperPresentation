// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>Reads and schedules HyperCodecs pictures on the playback worker.</summary>
internal static class VideoPlayback
{
    /// <summary>The shortest timer interval used when a picture is nearly due.</summary>
    private const double MinimumWait = 0.001;

    /// <summary>Plays the first video track in presentation order.</summary>
    /// <param name="path">The media file.</param>
    /// <param name="presentation">The destination for completed pictures.</param>
    /// <param name="cancellationToken">Cancels between packets and pictures and while waiting to present.</param>
    /// <returns>A task that completes at the end of the video.</returns>
    /// <exception cref="NotSupportedException">HyperCodecs does not support the container or any of its video tracks.</exception>
    internal static async Task PlayAsync(string path, VideoPresentation presentation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var media = MediaContainers.Open(path) ?? throw new NotSupportedException("HyperCodecs cannot open this media format.");
        using var decoder = CreateDecoder(media.Tracks, out var track);
        var session = new VideoSession(decoder, track, presentation, new(media.Tracks[track].Codec));
        var packet = new MediaPacket();
        while (Read(media, packet, cancellationToken))
        {
            await DecodeAsync(session, packet, cancellationToken).ConfigureAwait(false);
        }

        await FlushAsync(session, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Finds the first video track with a decoder.</summary>
    /// <param name="tracks">The container's tracks.</param>
    /// <param name="index">Receives the selected track index.</param>
    /// <returns>The decoder, owned by the caller.</returns>
    /// <exception cref="NotSupportedException">There is no supported video track.</exception>
    internal static VideoDecoder CreateDecoder(IReadOnlyList<MediaTrack> tracks, out int index)
    {
        for (index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            if (track.Kind == MediaTrackKind.Video && VideoDecoders.Create(track) is { } decoder)
            {
                return decoder;
            }
        }

        throw new NotSupportedException("HyperCodecs cannot decode any of the video's tracks.");
    }

    /// <summary>Decodes one container packet when it belongs to the selected track, then presents its pictures.</summary>
    /// <param name="session">The playback session.</param>
    /// <param name="packet">The packet read from the container.</param>
    /// <param name="cancellationToken">Cancels presentation.</param>
    /// <returns>A task that completes once the packet's pictures are handled.</returns>
    internal static ValueTask DecodeAsync(VideoSession session, MediaPacket packet, CancellationToken cancellationToken)
    {
        if (packet.Track != session.Track)
        {
            return ValueTask.CompletedTask;
        }

        session.Decoder.Decode(packet, session.Pictures);
        return PresentAsync(session, cancellationToken);
    }

    /// <summary>Drains the decoder's delayed pictures at the end of the stream and presents them.</summary>
    /// <param name="session">The playback session.</param>
    /// <param name="cancellationToken">Cancels presentation.</param>
    /// <returns>A task that completes once the remaining pictures are handled.</returns>
    internal static ValueTask FlushAsync(VideoSession session, CancellationToken cancellationToken)
    {
        session.Decoder.Flush(session.Pictures);
        return PresentAsync(session, cancellationToken);
    }

    /// <summary>Reads the next container packet, checking for cancellation before synchronous codec work.</summary>
    /// <param name="media">The open media container.</param>
    /// <param name="packet">The reusable packet to fill.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>Whether a packet was read.</returns>
    private static bool Read(MediaContainer media, MediaPacket packet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return media.ReadPacket(packet);
    }

    /// <summary>Publishes decoded pictures when due, then returns their planes to the decoder.</summary>
    /// <param name="session">The playback session holding the decoded pictures in presentation order.</param>
    /// <param name="cancellationToken">Cancels presentation.</param>
    /// <returns>A task that completes once all pictures in this batch are handled.</returns>
    private static async ValueTask PresentAsync(VideoSession session, CancellationToken cancellationToken)
    {
        var clock = session.Clock;
        try
        {
            foreach (var picture in session.Pictures)
            {
                await WaitAsync(clock.Elapsed, clock.SecondsFromStart(picture.Time), cancellationToken).ConfigureAwait(false);
                session.Presentation.Publish(picture, clock.Codec, cancellationToken);
            }
        }
        finally
        {
            foreach (var picture in session.Pictures)
            {
                session.Decoder.Recycle(picture);
            }

            session.Pictures.Clear();
        }
    }

    /// <summary>Waits only until the next picture is due, checking the monotonic clock after each wait.</summary>
    /// <param name="clock">The clock that began on the first picture.</param>
    /// <param name="seconds">The picture's time relative to the first; always finite because unknown times reuse the start.</param>
    /// <param name="cancellationToken">Cancels waiting.</param>
    /// <returns>A task that completes when the picture is due.</returns>
    private static async ValueTask WaitAsync(Stopwatch clock, double seconds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = seconds - clock.Elapsed.TotalSeconds;
        while (remaining > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(remaining, MinimumWait, 1)), cancellationToken).ConfigureAwait(false);
            remaining = seconds - clock.Elapsed.TotalSeconds;
        }
    }
}
