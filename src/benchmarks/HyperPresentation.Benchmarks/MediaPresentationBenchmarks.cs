// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using BenchmarkDotNet.Attributes;
using HyperCodecs;
using HyperCodecs.Images;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures encoded image import and the recurring video picture upload.</summary>
public class MediaPresentationBenchmarks
{
    /// <summary>The input width.</summary>
    private const int Width = 640;

    /// <summary>The input height.</summary>
    private const int Height = 360;

    /// <summary>The encoded still image.</summary>
    private ReadOnlyMemory<byte> _image;

    /// <summary>The video decoder's output plane buffers.</summary>
    private VideoFrame _picture = null!;

    /// <summary>The slot a decoded picture is converted into.</summary>
    private MediaPictureSlot _slot = null!;

    /// <summary>The video buffer handoff and surface.</summary>
    private VideoPresentation _video = null!;

    /// <summary>The handoff and surface of pictures an app decodes itself.</summary>
    private VideoPresentation _frames = null!;

    /// <summary>The app's source of decoded pictures.</summary>
    private FilledFrames _source = null!;

    /// <summary>The backend that accepts the frame upload.</summary>
    private CpuRenderBackend _backend = null!;

    /// <summary>Creates the inputs and warms the video buffer and surface.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var size = new ImageSize(Width, Height);
        var pixelBytes = new byte[size.RedGreenBlueAlphaByteCount];
        pixelBytes.AsSpan().Fill(byte.MaxValue);
        var encoded = new ArrayBufferWriter<byte>();
        ImageEncoders.Encode(ImageFileFormat.Png, pixelBytes, size, encoded, CancellationToken.None);
        _image = encoded.WrittenMemory;

        _picture = new(Width, Height, 0);
        _slot = new();
        _video = new(static () => { });
        _backend = new(static (_, _, _) => { });
        _frames = new(static () => { });
        _source = new(Width, Height);
        _ = PresentVideoPicture();
        _ = PresentSourcePicture();
    }

    /// <summary>Releases the video surface and its backing buffer.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _slot.Release();
        _video.Dispose();
        _frames.Dispose();
        _backend.Dispose();
    }

    /// <summary>Decodes a PNG into the renderer's pixel layout.</summary>
    /// <returns>The decoded picture.</returns>
    [Benchmark]
    public ImagePixels DecodePng() => ImagePixels.Decode(_image, CancellationToken.None);

    /// <summary>Converts a decoded video picture and uploads it onto the retained surface.</summary>
    /// <returns>The updated render surface.</returns>
    [Benchmark]
    public IRenderSurface? PresentVideoPicture()
    {
        _slot.Fill(_picture, MediaCodec.H264, 0, CancellationToken.None);
        _slot.Show(_video);
        return _video.GetSurface(_backend.Surfaces);
    }

    /// <summary>Copies a picture an app decoded itself and uploads it onto the retained surface.</summary>
    /// <returns>The updated render surface.</returns>
    [Benchmark]
    public IRenderSurface? PresentSourcePicture()
    {
        _ = _frames.Publish(_source);
        return _frames.GetSurface(_backend.Surfaces);
    }

    /// <summary>A source whose pictures are white, as an app's decoder would hand over.</summary>
    /// <param name="width">The pictures' width.</param>
    /// <param name="height">The pictures' height.</param>
    private sealed class FilledFrames(int width, int height) : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => width;

        /// <inheritdoc/>
        public int FrameHeight => height;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination)
        {
            destination.Fill(byte.MaxValue);
            return true;
        }
    }
}
