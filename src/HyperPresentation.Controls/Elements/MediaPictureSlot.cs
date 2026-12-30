// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs;
using HyperCodecs.Images;
using HyperCodecs.Video;

namespace HyperPresentation.Controls.Elements;

/// <summary>One decoded picture waiting to be shown: premultiplied blue, green, red and alpha bytes in a buffer that is used again.</summary>
[DebuggerDisplay("MediaPictureSlot: {Width}x{Height} at {Time} s")]
public sealed class MediaPictureSlot
{
    /// <summary>The pixels, or <see langword="null"/> before the slot is first filled or while its buffer is with the presentation.</summary>
    private byte[]? _pixels;

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Gets when the picture is shown, in seconds from the start of the media.</summary>
    public double Time { get; private set; }

    /// <summary>Converts a decoded picture into this slot.</summary>
    /// <param name="picture">The decoded picture.</param>
    /// <param name="codec">The codec, which picks the colour matrix.</param>
    /// <param name="time">When the picture is shown, in seconds.</param>
    /// <param name="cancellationToken">Cancels the conversion.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Fill(VideoFrame picture, MediaCodec codec, double time, CancellationToken cancellationToken) =>
        Fill(picture, codec, null, time, cancellationToken);

    /// <summary>Puts a decoded picture into this slot: as the pixels its decoder already holds when it holds them, and converted otherwise.</summary>
    /// <param name="picture">The decoded picture.</param>
    /// <param name="codec">The codec, which picks the colour matrix.</param>
    /// <param name="source">The decoder that gave the picture when its pictures arrive later, or <see langword="null"/>.</param>
    /// <param name="time">When the picture is shown, in seconds.</param>
    /// <param name="cancellationToken">Cancels the conversion.</param>
    public void Fill(VideoFrame picture, MediaCodec codec, IDeferredVideoDecoder? source, double time, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(picture);
        var length = new ImageSize(picture.Width, picture.Height).RedGreenBlueAlphaByteCount;
        if (_pixels is null || _pixels.Length < length)
        {
            Release();
            _pixels = ArrayPool<byte>.Shared.Rent(length);
        }

        var pixels = _pixels.AsSpan(0, length);
        if (source is null || !source.TryCopyPicture(picture, pixels))
        {
            LumaChromaConverter.ToBlueGreenRedAlpha(picture, VideoPresentation.MatrixFor(codec, picture.Height), pixels);
            VideoPresentation.ApplyAlpha(pixels, picture.Alpha, cancellationToken);
        }

        Width = picture.Width;
        Height = picture.Height;
        Time = time;
    }

    /// <summary>Gives the picture to a presentation and takes back the buffer of the picture it shows, so the next fill needs no new buffer.</summary>
    /// <param name="presentation">Where the picture goes.</param>
    public void Show(VideoPresentation presentation) => _pixels = presentation.Exchange(_pixels!, Width, Height);

    /// <summary>Gives the pixel buffer back to the pool.</summary>
    public void Release()
    {
        if (_pixels is null)
        {
            return;
        }

        ArrayPool<byte>.Shared.Return(_pixels);
        _pixels = null;
    }
}
