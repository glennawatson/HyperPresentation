// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.BrowserRun;

/// <summary>What a check expects, thrown as an error when it is not so. A page has no test runner, so the checks carry their own.</summary>
internal static class Expect
{
    /// <summary>The seconds a check waits for the page to do something.</summary>
    private const int PatienceSeconds = 10;

    /// <summary>The milliseconds a check gives the page its thread between looks.</summary>
    private const int LookMilliseconds = 5;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits of one channel of a pixel.</summary>
    private const int BitsPerChannel = 8;

    /// <summary>The mask of one channel of a pixel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>Gets the longest a check waits for the page to do something.</summary>
    internal static TimeSpan Patience => TimeSpan.FromSeconds(PatienceSeconds);

    /// <summary>Throws unless something is so.</summary>
    /// <param name="condition">What must be so.</param>
    /// <param name="what">What to say when it is not.</param>
    /// <exception cref="InvalidOperationException">The condition is not so.</exception>
    internal static void That(bool condition, string what)
    {
        if (!condition)
        {
            throw new InvalidOperationException(what);
        }
    }

    /// <summary>Reads one pixel of a frame.</summary>
    /// <param name="frame">The frame as premultiplied BGRA with the top line first.</param>
    /// <param name="width">The frame's width in pixels.</param>
    /// <param name="x">The pixel's x.</param>
    /// <param name="y">The pixel's y.</param>
    /// <returns>The pixel as 0xAARRGGBB, which is how its four bytes read as one number.</returns>
    internal static uint PixelOf(ReadOnlySpan<byte> frame, int width, int x, int y) =>
        MemoryMarshal.Read<uint>(frame.Slice(((y * width) + x) * BytesPerPixel, BytesPerPixel));

    /// <summary>Throws unless a pixel of a frame is close to a colour. A GPU may round a blend a step either way.</summary>
    /// <param name="frame">The frame as premultiplied BGRA with the top line first.</param>
    /// <param name="width">The frame's width in pixels.</param>
    /// <param name="place">The pixel's x and y.</param>
    /// <param name="argb">The colour expected as 0xAARRGGBB.</param>
    /// <param name="tolerance">The most each channel may differ.</param>
    internal static void Pixel(ReadOnlySpan<byte> frame, int width, (int X, int Y) place, uint argb, int tolerance)
    {
        var found = PixelOf(frame, width, place.X, place.Y);
        var close = true;
        for (var shift = 0; shift < BytesPerPixel * BitsPerChannel; shift += BitsPerChannel)
        {
            var difference = (int)((found >> shift) & ChannelMask) - (int)((argb >> shift) & ChannelMask);
            close &= Math.Abs(difference) <= tolerance;
        }

        That(close, $"The pixel at {place} is {found:X8}, not {argb:X8}.");
    }

    /// <summary>Waits until something is so, giving the page its thread between looks, and throws when it takes too long.</summary>
    /// <param name="condition">What must become so.</param>
    /// <param name="what">What to say when it does not.</param>
    /// <returns>A task that completes when it is so.</returns>
    internal static async Task EventuallyAsync(Func<bool> condition, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        using var looks = new PeriodicTimer(TimeSpan.FromMilliseconds(LookMilliseconds));
        while (!condition())
        {
            That(!patience.IsCancellationRequested, $"Waited {PatienceSeconds} seconds: {what}");
            _ = await looks.WaitForNextTickAsync(CancellationToken.None);
        }
    }
}
