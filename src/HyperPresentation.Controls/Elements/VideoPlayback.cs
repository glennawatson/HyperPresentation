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
        using var decoder = CreateDecoder(media, out var track);
        var presentationClock = new VideoClock(media.Tracks[track].Codec);
        var packet = new MediaPacket();
        var pictures = new List<VideoFrame>();
        while (Read(media, packet, cancellationToken))
        {
            if (packet.Track != track)
            {
                continue;
            }

            decoder.Decode(packet, pictures);
            await PresentAsync(decoder, pictures, presentation, presentationClock, cancellationToken).ConfigureAwait(false);
        }

        decoder.Flush(pictures);
        await PresentAsync(decoder, pictures, presentation, presentationClock, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Finds the first video track with a decoder.</summary>
    /// <param name="media">The media container.</param>
    /// <param name="index">Receives the selected track index.</param>
    /// <returns>The decoder, owned by the caller.</returns>
    /// <exception cref="NotSupportedException">There is no supported video track.</exception>
    private static VideoDecoder CreateDecoder(MediaContainer media, out int index)
    {
        var tracks = media.Tracks;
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
    /// <param name="decoder">The picture decoder.</param>
    /// <param name="pictures">Decoded pictures in presentation order.</param>
    /// <param name="presentation">The video display.</param>
    /// <param name="clock">The session's playback timing and colour information.</param>
    /// <param name="cancellationToken">Cancels presentation.</param>
    /// <returns>A task that completes once all pictures in this batch are handled.</returns>
    private static async ValueTask PresentAsync(
        VideoDecoder decoder,
        List<VideoFrame> pictures,
        VideoPresentation presentation,
        VideoClock clock,
        CancellationToken cancellationToken)
    {
        try
        {
            foreach (var picture in pictures)
            {
                var time = double.IsFinite(picture.Time) ? picture.Time : clock.Start;
                if (!clock.Elapsed.IsRunning)
                {
                    clock.Start = time;
                    clock.Elapsed.Start();
                }

                await WaitAsync(clock.Elapsed, time - clock.Start, cancellationToken).ConfigureAwait(false);
                presentation.Publish(picture, clock.Codec, cancellationToken);
            }
        }
        finally
        {
            foreach (var picture in pictures)
            {
                decoder.Recycle(picture);
            }

            pictures.Clear();
        }
    }

    /// <summary>Waits only until the next picture is due, checking the monotonic clock after each wait.</summary>
    /// <param name="clock">The clock that began on the first picture.</param>
    /// <param name="seconds">The picture's time relative to the first.</param>
    /// <param name="cancellationToken">Cancels waiting.</param>
    /// <returns>A task that completes when the picture is due.</returns>
    private static async ValueTask WaitAsync(Stopwatch clock, double seconds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = seconds - clock.Elapsed.TotalSeconds;
        while (double.IsFinite(remaining) && remaining > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(remaining, MinimumWait, 1)), cancellationToken).ConfigureAwait(false);
            remaining = seconds - clock.Elapsed.TotalSeconds;
        }
    }

    /// <summary>The current video's format and playback origin.</summary>
    /// <param name="codec">The selected video track's codec.</param>
    [DebuggerDisplay("VideoClock {Codec}: {Start}")]
    private sealed class VideoClock(MediaCodec codec)
    {
        /// <summary>Gets the selected video codec.</summary>
        internal MediaCodec Codec { get; } = codec;

        /// <summary>Gets the monotonic clock that starts with the first picture.</summary>
        internal Stopwatch Elapsed { get; } = new();

        /// <summary>Gets or sets the timestamp of the first picture.</summary>
        internal double Start { get; set; }
    }
}
