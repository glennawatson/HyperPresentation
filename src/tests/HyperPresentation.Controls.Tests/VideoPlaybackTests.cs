// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks track selection, packet filtering and picture timing in <see cref="VideoPlayback"/>.</summary>
public sealed class VideoPlaybackTests
{
    /// <summary>Verifies that a file HyperCodecs cannot open as media is rejected.</summary>
    /// <param name="cancellationToken">Cancels file writes and playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayAsync_UnknownFormat_ThrowsNotSupported(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteAsync("notes.txt", "not a video"u8.ToArray(), cancellationToken);
        using var presentation = new VideoPresentation(static () => { });

        await Assert.That(async () => await VideoPlayback.PlayAsync(file.Path, presentation, cancellationToken)).Throws<NotSupportedException>();
    }

    /// <summary>Verifies that tracks that are not video, or have no decoder, are skipped for the first decodable video track.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateDecoder_SkipsAudioAndUnsupportedVideo()
    {
        const int decodable = 2;
        MediaTrack[] tracks =
        [
            MediaFiles.AudioTrack(0),
            new(1, MediaTrackKind.Video, MediaCodec.Unknown, 0, 0, 0, MediaFiles.VideoSide, MediaFiles.VideoSide, default),
            MediaFiles.MotionJpegTrack(decodable),
        ];

        using var decoder = VideoPlayback.CreateDecoder(tracks, out var index);

        await Assert.That(index).IsEqualTo(decodable);
    }

    /// <summary>Verifies that a container with no decodable video track is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateDecoder_NoVideoTrack_ThrowsNotSupported()
    {
        MediaTrack[] tracks = [MediaFiles.AudioTrack(0)];

        await Assert.That(() => VideoPlayback.CreateDecoder(tracks, out _)).Throws<NotSupportedException>();
    }

    /// <summary>Verifies that a packet from another track is not decoded or presented.</summary>
    /// <param name="cancellationToken">Cancels decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecodeAsync_OtherTrack_PresentsNothing(CancellationToken cancellationToken)
    {
        using var presentation = new VideoPresentation(static () => { });
        using var decoder = VideoPlayback.CreateDecoder([MediaFiles.MotionJpegTrack(0)], out var track);
        var session = new VideoSession(decoder, track, presentation, new(MediaCodec.MotionJpeg));
        var packet = new MediaPacket();
        MediaFiles.Fill(packet, track + 1, 0, MediaFiles.Jpeg(byte.MaxValue, cancellationToken).Span);

        await VideoPlayback.DecodeAsync(session, packet, cancellationToken);

        await Assert.That(presentation.Size.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that a picture with no timestamp is presented at once, at the playback start.</summary>
    /// <param name="cancellationToken">Cancels decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecodeAsync_UnknownTime_PresentsImmediately(CancellationToken cancellationToken)
    {
        using var presentation = new VideoPresentation(static () => { });
        using var decoder = VideoPlayback.CreateDecoder([MediaFiles.MotionJpegTrack(0)], out var track);
        var session = new VideoSession(decoder, track, presentation, new(MediaCodec.MotionJpeg));
        var packet = new MediaPacket();
        MediaFiles.Fill(packet, track, double.NaN, MediaFiles.Jpeg(byte.MaxValue, cancellationToken).Span);

        await VideoPlayback.DecodeAsync(session, packet, cancellationToken);
        await VideoPlayback.FlushAsync(session, cancellationToken);

        await Assert.That(presentation.Size.Width).IsEqualTo(MediaFiles.VideoSide);
        await Assert.That(session.Clock.Elapsed.IsRunning).IsTrue();
        await Assert.That(session.Pictures.Count).IsEqualTo(0);
    }
}
