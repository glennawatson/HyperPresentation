// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the plain managed parts of the Win32 window helpers: which system cursor each pointer cursor uses, the bitmap header a frame is
/// copied with, and the sizes of the native structures. These run on every system; the class carries the Windows annotation only because
/// the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32CursorsTests
{
    /// <summary>The IDC id of the arrow cursor.</summary>
    private const nint Arrow = 32_512;

    /// <summary>The width the header is written for.</summary>
    private const int FrameWidth = 640;

    /// <summary>The height the header is written for.</summary>
    private const int FrameHeight = 480;

    /// <summary>The size of a BITMAPINFOHEADER.</summary>
    private const int HeaderSize = 40;

    /// <summary>The size of a TRACKMOUSEEVENT on 64-bit Windows.</summary>
    private const int TrackMouseSize = 24;

    /// <summary>The size of a CHOOSECOLORW on 64-bit Windows.</summary>
    private const int ChooseColorSize = 72;

    /// <summary>The offset of the width in the header.</summary>
    private const int WidthOffset = 4;

    /// <summary>The offset of the height in the header.</summary>
    private const int HeightOffset = 8;

    /// <summary>The offset of the plane count in the header.</summary>
    private const int PlanesOffset = 12;

    /// <summary>The offset of the bits per pixel in the header.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The bits in a pixel of the frame.</summary>
    private const short BitsPerPixel = 32;

    /// <summary>The byte the header memory starts filled with, to show it is cleared first.</summary>
    private const byte Dirty = 0xAB;

    /// <summary>The distinct IDC ids the cursors map to, which must all differ except the fallback.</summary>
    private const int DistinctCursors = 7;

    /// <summary>The bytes of a pixel of the frame.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bytes from one row to the next of a frame padded by sixteen pixels.</summary>
    private const int PaddedStride = (FrameWidth + 16) * PixelBytes;

    /// <summary>The most pixels a side or the padding has in the fuzz test.</summary>
    private const int MostPixels = 2_000;

    /// <summary>The initial color given to the chooser structure.</summary>
    private const uint StartColor = 0x00112233;

    /// <summary>The flags given to the chooser structure.</summary>
    private const uint ChooserFlags = 3;

    /// <summary>Verifies that each pointer cursor maps to its own system cursor and an unknown one falls back to the arrow.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EachPointerCursor_MapsToASystemCursor()
    {
        var all = new HashSet<nint>();
        foreach (var cursor in Enum.GetValues<PointerCursor>())
        {
            _ = all.Add(Win32Cursors.For(cursor));
        }

        await Assert.That(all.Count).IsEqualTo(DistinctCursors);
        await Assert.That(Win32Cursors.For(PointerCursor.Arrow)).IsEqualTo(Arrow);
        await Assert.That(Win32Cursors.For((PointerCursor)(-1))).IsEqualTo(Arrow);
    }

    /// <summary>Verifies that the bitmap header describes a top-down 32 bit frame and clears the memory it is written to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapHeader_DescribesATopDownFrame()
    {
        var header = WriteHeader();

        await Assert.That(BitConverter.ToInt32(header, 0)).IsEqualTo(HeaderSize);
        await Assert.That(BitConverter.ToInt32(header, WidthOffset)).IsEqualTo(FrameWidth);
        await Assert.That(BitConverter.ToInt32(header, HeightOffset)).IsEqualTo(-FrameHeight);
        await Assert.That(BitConverter.ToInt16(header, PlanesOffset)).IsEqualTo((short)1);
        await Assert.That(BitConverter.ToInt16(header, BitCountOffset)).IsEqualTo(BitsPerPixel);
        await Assert.That(header[HeaderSize - 1]).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that a header written for rows that are padded is as wide as a row, so GDI finds the next row, while the height stays the frame's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapHeader_PaddedRows_AreAsWideAsARow()
    {
        var header = WriteHeader(PaddedStride);

        await Assert.That(BitConverter.ToInt32(header, WidthOffset)).IsEqualTo(PaddedStride / PixelBytes);
        await Assert.That(BitConverter.ToInt32(header, HeightOffset)).IsEqualTo(-FrameHeight);
    }

    /// <summary>Verifies that a frame is accepted when its rows hold the width, are whole pixels apart and are all in the buffer, and refused for each way it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HoldsFrame_ChecksTheRowsAndTheBuffer()
    {
        SurfaceSize size = new(FrameWidth, FrameHeight);
        const int tight = FrameWidth * PixelBytes;
        const int whole = tight * FrameHeight;

        using (Assert.Multiple())
        {
            await Assert.That(Win32Cursors.HoldsFrame(whole, size, tight)).IsTrue();
            await Assert.That(Win32Cursors.HoldsFrame(whole + PixelBytes, size, tight)).IsTrue();
            await Assert.That(Win32Cursors.HoldsFrame(whole - 1, size, tight)).IsFalse();
            await Assert.That(Win32Cursors.HoldsFrame(whole, size, tight - PixelBytes)).IsFalse();
            await Assert.That(Win32Cursors.HoldsFrame(whole + whole, size, tight + 1)).IsFalse();
            await Assert.That(Win32Cursors.HoldsFrame(int.MaxValue, size, int.MaxValue - 1)).IsFalse();
        }
    }

    /// <summary>Verifies that for any frame size and padding a buffer of exactly its rows is accepted, and one byte less, a row that is a byte off or a row too narrow is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task HoldsFrame_AnyPaddedFrame_FollowsItsRows()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostPixels], Gen.Int[1, MostPixels], Gen.Int[0, MostPixels]).Sample(
            (width, height, padding) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                SurfaceSize size = new(width, height);
                var stride = (width + padding) * PixelBytes;
                var length = stride * height;
                return Win32Cursors.HoldsFrame(length, size, stride)
                    && !Win32Cursors.HoldsFrame(length - 1, size, stride)
                    && !Win32Cursors.HoldsFrame(length + stride, size, stride + 1)
                    && !Win32Cursors.HoldsFrame(length + stride, size, (width * PixelBytes) - PixelBytes);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the native structures have the sizes Windows expects and carry what they are given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeStructures_HaveTheSizesWindowsExpects()
    {
        if (!Environment.Is64BitProcess)
        {
            Skip.Test("The sizes checked are those of 64-bit Windows.");
            return;
        }

        var track = new TrackMouseRequest(1);
        var choice = new ColorChoice(1, StartColor, 0, ChooserFlags);

        await Assert.That(Marshal.SizeOf<TrackMouseRequest>()).IsEqualTo(TrackMouseSize);
        await Assert.That((int)track.Size).IsEqualTo(TrackMouseSize);
        await Assert.That(Marshal.SizeOf<ColorChoice>()).IsEqualTo(ChooseColorSize);
        await Assert.That((int)choice.Size).IsEqualTo(ChooseColorSize);
        await Assert.That(choice.Result).IsEqualTo(StartColor);
        await Assert.That(choice.Flags).IsEqualTo(ChooserFlags);
    }

    /// <summary>Writes a bitmap header over memory that starts dirty.</summary>
    /// <returns>The header bytes.</returns>
    private static byte[] WriteHeader()
    {
        var header = new byte[HeaderSize];
        header.AsSpan().Fill(Dirty);
        Win32Cursors.WriteBitmapHeader(header, new(FrameWidth, FrameHeight));

        return header;
    }

    /// <summary>Writes a bitmap header for rows a stride apart over memory that starts dirty.</summary>
    /// <param name="stride">The bytes from one row to the next.</param>
    /// <returns>The header bytes.</returns>
    private static byte[] WriteHeader(int stride)
    {
        var header = new byte[HeaderSize];
        header.AsSpan().Fill(Dirty);
        Win32Cursors.WriteBitmapHeader(header, new(FrameWidth, FrameHeight), stride);

        return header;
    }
}
