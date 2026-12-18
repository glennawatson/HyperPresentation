// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperCodecs;
using HyperCodecs.Images.Jpeg;
using HyperCodecs.Matroska;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Builds small media inputs for the image and video tests.</summary>
internal static class MediaFiles
{
    /// <summary>The width and height of the test video pictures.</summary>
    internal const int VideoSide = 16;

    /// <summary>The sample rate of the test audio track.</summary>
    private const int AudioRate = 48_000;

    /// <summary>The channels of the test audio track.</summary>
    private const int AudioChannels = 2;

    /// <summary>The bits per sample of the test audio track.</summary>
    private const int AudioBits = 16;

    /// <summary>The quality of the JPEG frames.</summary>
    private const int JpegQuality = 90;

    /// <summary>Writes a Matroska Motion JPEG video with flat grey frames into a new temporary directory.</summary>
    /// <param name="shades">The grey value of each frame, in order.</param>
    /// <param name="frameDuration">The time between frames.</param>
    /// <param name="cancellationToken">Cancels encoding and writing.</param>
    /// <returns>The file, which deletes its directory when disposed.</returns>
    internal static async Task<TemporaryFile> WriteVideoAsync(byte[] shades, TimeSpan frameDuration, CancellationToken cancellationToken)
    {
        var bytes = new ArrayBufferWriter<byte>();
        var track = new MatroskaVideoTrack(MatroskaVideoCodec.MotionJpeg, VideoSide, VideoSide, default, frameDuration);
        var frames = new MatroskaVideoFrame[shades.Length];
        for (var index = 0; index < shades.Length; index++)
        {
            frames[index] = new(Jpeg(shades[index], cancellationToken), frameDuration * index, true);
        }

        MatroskaVideoEncoder.Encode(track, frames, bytes, cancellationToken);
        return await WriteAsync("sample.mkv", bytes.WrittenMemory, cancellationToken);
    }

    /// <summary>Hands a blank picture to a presentation as the playback does, and returns what it gives back to the pool.</summary>
    /// <param name="presentation">The presentation.</param>
    /// <param name="width">The picture's width.</param>
    /// <param name="height">The picture's height.</param>
    /// <returns><see langword="true"/> when the presentation took the picture.</returns>
    internal static bool Show(VideoPresentation presentation, int width, int height)
    {
        var pixels = ArrayPool<byte>.Shared.Rent(width * height * sizeof(uint));
        var back = presentation.Exchange(pixels, width, height);
        if (back is not null)
        {
            ArrayPool<byte>.Shared.Return(back);
        }

        return !ReferenceEquals(back, pixels);
    }

    /// <summary>Writes bytes to a named file in a new temporary directory.</summary>
    /// <param name="name">The file name, including its extension.</param>
    /// <param name="bytes">The file contents.</param>
    /// <param name="cancellationToken">Cancels writing.</param>
    /// <returns>The file, which deletes its directory when disposed.</returns>
    internal static async Task<TemporaryFile> WriteAsync(string name, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        var file = TemporaryFile.Create(name);
        await File.WriteAllBytesAsync(file.Path, bytes, cancellationToken);
        return file;
    }

    /// <summary>Encodes a flat, opaque grey picture.</summary>
    /// <param name="shade">The grey value of every pixel.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The encoded picture.</returns>
    internal static ReadOnlyMemory<byte> Jpeg(byte shade, CancellationToken cancellationToken)
    {
        var pixels = new byte[VideoSide * VideoSide];
        pixels.AsSpan().Fill(shade);
        var output = new ArrayBufferWriter<byte>();
        JpegEncoder.EncodeGray(pixels, new(VideoSide, VideoSide), JpegQuality, output, cancellationToken);
        return output.WrittenMemory;
    }

    /// <summary>Makes a Motion JPEG video track description of the test picture size.</summary>
    /// <param name="index">The track's index in its container.</param>
    /// <returns>The track.</returns>
    internal static MediaTrack MotionJpegTrack(int index) => new(index, MediaTrackKind.Video, MediaCodec.MotionJpeg, 0, 0, 0, VideoSide, VideoSide, default);

    /// <summary>Makes a stereo 16-bit PCM audio track description.</summary>
    /// <param name="index">The track's index in its container.</param>
    /// <returns>The track.</returns>
    internal static MediaTrack AudioTrack(int index) => new(index, MediaTrackKind.Audio, MediaCodec.Pcm, AudioRate, AudioChannels, AudioBits, 0, 0, default);

    /// <summary>Fills a packet with one encoded picture.</summary>
    /// <param name="packet">The packet to fill.</param>
    /// <param name="track">The track the packet belongs to.</param>
    /// <param name="time">The presentation time in seconds.</param>
    /// <param name="data">The encoded picture.</param>
    internal static void Fill(MediaPacket packet, int track, double time, ReadOnlySpan<byte> data) =>
        data.CopyTo(packet.Begin(track, data.Length, time, 0, true));
}
