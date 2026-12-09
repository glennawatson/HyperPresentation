// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperCodecs.Images;
using HyperCodecs.Images.Jpeg;
using HyperCodecs.Matroska;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the encoded image and video paths that feed HyperPresentation controls.</summary>
public sealed class MediaTests
{
    /// <summary>The size of the video pictures.</summary>
    private const int VideoSide = 16;

    /// <summary>The size of the window presenting the video.</summary>
    private const int WindowSide = 32;

    /// <summary>The time between pictures in the test video.</summary>
    private const int FrameMilliseconds = 40;

    /// <summary>The quality of the JPEG frames.</summary>
    private const int JpegQuality = 90;

    /// <summary>Decodes different registered formats into the same premultiplied BGRA pixels.</summary>
    /// <param name="format">The format of the encoded bytes.</param>
    /// <param name="cancellationToken">Cancels encoding and decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ImageFileFormat.Png)]
    [Arguments(ImageFileFormat.Qoi)]
    public async Task Decode_UsesTheFormatRegistryAndConvertsAlpha(ImageFileFormat format, CancellationToken cancellationToken)
    {
        var bytes = new ArrayBufferWriter<byte>();
        ImageEncoders.Encode(format, [0xFF, 0x80, 0x40, 0x80], new(1, 1), bytes, cancellationToken);

        var image = ImagePixels.Decode(bytes.WrittenMemory, cancellationToken);

        ReadOnlySpan<byte> expected = [0x20, 0x40, 0x80, 0x80];
        await Assert.That(image.Bgra.Span.SequenceEqual(expected)).IsTrue();
        await Assert.That(image.IsComplete).IsTrue();
    }

    /// <summary>Renders SVG artwork at the size requested by the control.</summary>
    /// <param name="cancellationToken">Cancels rendering.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderSvg_UsesTheRequestedViewport(CancellationToken cancellationToken)
    {
        var svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1 1"><rect width="1" height="1" fill="red"/></svg>"""u8.ToArray();
        var image = ImagePixels.RenderSvg(svg, new(VideoSide, VideoSide), cancellationToken);

        await Assert.That(image.Width).IsEqualTo(VideoSide);
        ReadOnlySpan<byte> expected = [0x00, 0x00, 0xFF, 0xFF];
        await Assert.That(image.Bgra.Span[..sizeof(uint)].SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Plays a real Matroska video and draws the last picture through an image view.</summary>
    /// <param name="cancellationToken">Cancels media playback and test file writes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayVideo_DecodesAndPresentsTheLastPicture(CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("hyperpresentation-media-");
        var path = Path.Combine(directory.FullName, "sample.mkv");
        try
        {
            var bytes = new ArrayBufferWriter<byte>();
            var duration = TimeSpan.FromMilliseconds(FrameMilliseconds);
            var track = new MatroskaVideoTrack(MatroskaVideoCodec.MotionJpeg, VideoSide, VideoSide, default, duration);
            MatroskaVideoFrame[] frames = [new(Jpeg(0, cancellationToken), TimeSpan.Zero, true), new(Jpeg(byte.MaxValue, cancellationToken), duration, true)];
            MatroskaVideoEncoder.Encode(track, frames, bytes, cancellationToken);
            await File.WriteAllBytesAsync(path, bytes.WrittenMemory, cancellationToken);

            using var window = new FakeWindow(WindowSide, WindowSide);
            using var view = new ImageView { Description = "Video" };
            using var ui = UiWindow.Attach(window, view, new("Media", 0, 0));
            await ui.PlayVideoAsync(view, path, cancellationToken);
            ui.Draw();

            var center = (WindowSide / (1 + 1) * window.Cpu.Stride) + (WindowSide / (1 + 1) * sizeof(uint));
            await Assert.That(view.VideoSize.Width).IsEqualTo(VideoSide);
            await Assert.That(window.Cpu.FramePixels.Slice(center, sizeof(uint)).IndexOfAnyExcept(byte.MaxValue)).IsEqualTo(-1);
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }
    }

    /// <summary>Encodes a flat, opaque picture for the video.</summary>
    /// <param name="shade">The grayscale value of every pixel.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The encoded picture.</returns>
    private static ReadOnlyMemory<byte> Jpeg(byte shade, CancellationToken cancellationToken)
    {
        var pixels = new byte[VideoSide * VideoSide];
        pixels.AsSpan().Fill(shade);
        var output = new ArrayBufferWriter<byte>();
        JpegEncoder.EncodeGray(pixels, new(VideoSide, VideoSide), JpegQuality, output, cancellationToken);
        return output.WrittenMemory;
    }
}
