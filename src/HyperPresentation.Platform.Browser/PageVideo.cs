// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>The browser's video decoder for one video, on a real page.</summary>
/// <remarks>
/// Every member is one call to the page, which only a browser can answer, so the class is checked by the tests that run in a
/// browser and left out of the coverage of the tests that do not.
/// </remarks>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageVideo")]
public sealed class PageVideo : IPageVideo
{
    /// <summary>The numbers that tell of one picture: its id, width, height and time.</summary>
    private const int PictureNumbers = 4;

    /// <summary>Where a picture's height is among its numbers.</summary>
    private const int HeightAt = 2;

    /// <summary>Where a picture's time is among its numbers.</summary>
    private const int TimeAt = 3;

    /// <summary>The decoder's state in the page.</summary>
    private readonly JSObject _video;

    /// <summary>Whether the decoder was let go.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PageVideo"/> class.</summary>
    /// <param name="video">The decoder's state in the page.</param>
    private PageVideo(JSObject video) => _video = video;

    /// <inheritdoc/>
    public int OnTheWay
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.VideoOnTheWay(_video);
    }

    /// <inheritdoc/>
    public string Failure
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.VideoFailure(_video);
    }

    /// <summary>Makes the browser's decoder for a video, when the browser has one a page can give packets to.</summary>
    /// <param name="settings">The codec as the browser names it, the size of the pictures, and what the codec needs first.</param>
    /// <returns>The decoder, or <see langword="null"/> in a browser that has none.</returns>
    public static IPageVideo? Open(BrowserVideoSettings settings)
    {
        if (!NativeMethods.VideoAvailable())
        {
            return null;
        }

        var description = settings.Description.Span;
        var video = NativeMethods.VideoOpen(settings.Codec, settings.Width, settings.Height, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(description), description.Length));
        return new PageVideo(video);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<bool> SupportedAsync() => NativeMethods.VideoSupportedAsync(_video);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Decode(ReadOnlySpan<byte> data, double time, bool isKey) =>
        NativeMethods.VideoDecode(_video, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(data), data.Length), time, isKey);

    /// <inheritdoc/>
    public bool TryNext(out BrowserPicture picture)
    {
        Span<double> numbers = stackalloc double[PictureNumbers];
        if (!NativeMethods.VideoNext(_video, numbers))
        {
            picture = default;
            return false;
        }

        picture = new((int)numbers[0], (int)numbers[1], (int)numbers[HeightAt], numbers[TimeAt]);
        return true;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Copy(int id, Span<byte> pixels) => NativeMethods.VideoCopy(_video, id, pixels);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Drop(int id) => NativeMethods.VideoDrop(_video, id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task WaitForPictureAsync() => NativeMethods.VideoWaitAsync(_video);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task FinishAsync() => NativeMethods.VideoFinishAsync(_video);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset() => NativeMethods.VideoReset(_video);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NativeMethods.VideoClose(_video);
        _video.Dispose();
    }
}
