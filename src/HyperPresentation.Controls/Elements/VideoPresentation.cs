// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using HyperCodecs;
using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperCodecs.Video;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Keeps only the latest video picture and its reusable render surface.</summary>
/// <param name="requestFrame">Wakes the native window when a picture arrives.</param>
[DebuggerDisplay("VideoPresentation {_size}")]
public sealed class VideoPresentation(Action requestFrame) : IDisposable
{
    /// <summary>Protects the handoff from the decoder to the rendering thread.</summary>
    private readonly Lock _gate = new();

    /// <summary>The current picture, retained for backend changes.</summary>
    private byte[]? _pixels;

    /// <summary>The current picture's size.</summary>
    private SurfaceSize _size;

    /// <summary>The surface's factory.</summary>
    private IRenderSurfaceFactory? _factory;

    /// <summary>The surface containing the last upload.</summary>
    private IRenderSurface? _surface;

    /// <summary>Whether the latest picture still needs an upload.</summary>
    private bool _changed;

    /// <summary>Stops playback when the window or view ends.</summary>
    private CancellationTokenSource? _playback;

    /// <summary>Whether the presentation no longer accepts pictures.</summary>
    private bool _disposed;

    /// <summary>Gets the decoded picture size, or the empty size before playback produces a picture.</summary>
    public SurfaceSize Size
    {
        get
        {
            lock (_gate)
            {
                return _size;
            }
        }
    }

    /// <summary>Selects the colour matrix: full-range BT.601 for codecs that store JPEG-style colour, otherwise the matrix for the picture height.</summary>
    /// <param name="codec">The video codec.</param>
    /// <param name="height">The picture height.</param>
    /// <returns>The matrix that turns the picture into RGB.</returns>
    public static ColorMatrix MatrixFor(MediaCodec codec, int height) =>
        codec is MediaCodec.MotionJpeg or MediaCodec.MotionJpeg2000 or MediaCodec.ScreenVideo or MediaCodec.ScreenVideo2
            ? ColorMatrix.Bt601Full
            : ColorMatrix.For(height);

    /// <summary>Applies the video opacity plane to packed colours.</summary>
    /// <param name="pixels">The colour pixels.</param>
    /// <param name="alpha">The optional opacity plane.</param>
    /// <param name="cancellationToken">Cancels conversion.</param>
    public static void ApplyAlpha(Span<byte> pixels, ReadOnlySpan<byte> alpha, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const int alphaOffset = 3;
        var covered = pixels[..(alpha.Length * sizeof(uint))];
        for (var index = 0; index < alpha.Length; index++)
        {
            covered[(index * sizeof(uint)) + alphaOffset] = alpha[index];
        }

        // The colour channels are multiplied alike, so the BGRA order of the pixels does not matter.
        ImageAlpha.Premultiply(covered, covered);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _playback?.Cancel();
            _playback?.Dispose();
            _playback = null;
            Return(_pixels);
            _pixels = null;
            _surface?.Dispose();
            _surface = null;
        }
    }

    /// <summary>Starts decoding without blocking the window thread.</summary>
    /// <param name="path">The video file.</param>
    /// <param name="cancellationToken">Cancels playback.</param>
    /// <returns>The playback task.</returns>
    public Task StartAsync(string path, CancellationToken cancellationToken)
    {
        var playback = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // The token is read now because Dispose may release the source before the worker starts.
        var token = playback.Token;
        lock (_gate)
        {
            _playback = playback;
        }

        return Task.Run(() => RunAsync(path, playback, token), CancellationToken.None);
    }

    /// <summary>Replaces the pending frame with the latest decoded picture and requests a draw.</summary>
    /// <param name="picture">The decoder's picture.</param>
    /// <param name="codec">The codec, used to select the picture's colour range.</param>
    /// <param name="cancellationToken">Cancels colour conversion or delivery.</param>
    public void Publish(VideoFrame picture, MediaCodec codec, CancellationToken cancellationToken)
    {
        var size = new ImageSize(picture.Width, picture.Height);
        var length = size.RedGreenBlueAlphaByteCount;
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            var pixels = buffer.AsSpan(0, length);
            LumaChromaConverter.ToBlueGreenRedAlpha(picture, MatrixFor(codec, picture.Height), pixels);
            ApplyAlpha(pixels, picture.Alpha, cancellationToken);
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                var previous = _pixels;
                _pixels = buffer;
                buffer = previous;
                _size = new(size.Width, size.Height);
                _changed = true;
                requestFrame();
            }
        }
        finally
        {
            Return(buffer);
        }
    }

    /// <summary>Replaces the pending frame with the latest picture of a source an app decodes itself, and requests a draw.</summary>
    /// <param name="source">The source.</param>
    /// <returns><see langword="true"/> when the source gave a picture.</returns>
    public bool Publish(IFrameSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var width = source.FrameWidth;
        var height = source.FrameHeight;
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        var length = new ImageSize(width, height).RedGreenBlueAlphaByteCount;
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            if (!source.TryCopyFrame(buffer.AsSpan(0, length)))
            {
                return false;
            }

            lock (_gate)
            {
                if (_disposed)
                {
                    return false;
                }

                var previous = _pixels;
                _pixels = buffer;
                buffer = previous;
                _size = new(width, height);
                _changed = true;
                requestFrame();
                return true;
            }
        }
        finally
        {
            Return(buffer);
        }
    }

    /// <summary>Gets the latest picture as a surface on the current backend.</summary>
    /// <param name="factory">The current surface factory.</param>
    /// <returns>A surface, or null before the first picture.</returns>
    public IRenderSurface? GetSurface(IRenderSurfaceFactory factory)
    {
        lock (_gate)
        {
            if (_pixels is not { } pixels)
            {
                return null;
            }

            if (_surface is not { } surface || surface.Width != _size.Width || surface.Height != _size.Height || !ReferenceEquals(_factory, factory))
            {
                var replacement = factory.Create(_size.Width, _size.Height);
                _surface?.Dispose();
                _surface = replacement;
                _factory = factory;
                _changed = true;
            }

            if (_changed)
            {
                _changed = !_surface.Write(pixels, static (target, in bytes) => ElementImages.CopyRows(target, bytes));
            }

            return _surface;
        }
    }

    /// <summary>Returns a picture buffer when there is one.</summary>
    /// <param name="pixels">The buffer to release.</param>
    private static void Return(byte[]? pixels)
    {
        if (pixels is not null)
        {
            ArrayPool<byte>.Shared.Return(pixels);
        }
    }

    /// <summary>Decodes the file and releases the linked cancellation source.</summary>
    /// <param name="path">The video file.</param>
    /// <param name="playback">The linked source that stops this playback.</param>
    /// <param name="cancellationToken">The source's token.</param>
    /// <returns>The playback task.</returns>
    private async Task RunAsync(string path, CancellationTokenSource playback, CancellationToken cancellationToken)
    {
        try
        {
            await VideoPlayback.PlayAsync(path, this, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                // Dispose cancels the source only while it is still stored, so clearing it here stops a later cancel of a disposed source.
                _playback = null;
            }

            // Disposing twice is harmless when Dispose already released the source.
            playback.Dispose();
        }
    }
}
