// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Constants and small helpers for Win32 windows: cursors, struct offsets, modifier keys and the frame bitmap header.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Cursors
{
    /// <summary>The first window width in pixels.</summary>
    public static readonly int InitialWidth = 1024;

    /// <summary>The first window height in pixels.</summary>
    public static readonly int InitialHeight = 768;

    /// <summary>The system arrow cursor id.</summary>
    public static readonly nint Arrow = 32_512;

    /// <summary>The offset of the window procedure in a WNDCLASSEXW.</summary>
    public static readonly int ProcedureOffset = 8;

    /// <summary>The offset of the module handle in a WNDCLASSEXW.</summary>
    public static readonly int InstanceOffset = 24;

    /// <summary>The offset of the class name in a WNDCLASSEXW.</summary>
    public static readonly int ClassNameOffset = 64;

    /// <summary>The mask of the hit test code in the lParam of WM_SETCURSOR.</summary>
    public static readonly nint HitTestMask = 0xFFFF;

    /// <summary>The hit test code of the client area, HTCLIENT.</summary>
    public static readonly nint ClientHit = 1;

    /// <summary>The system I-beam cursor id.</summary>
    private const nint IBeam = 32_513;

    /// <summary>The system cross cursor id.</summary>
    private const nint Cross = 32_515;

    /// <summary>The system four arrow cursor id.</summary>
    private const nint SizeAll = 32_646;

    /// <summary>The system left and right arrow cursor id.</summary>
    private const nint SizeAcross = 32_644;

    /// <summary>The system up and down arrow cursor id.</summary>
    private const nint SizeDown = 32_645;

    /// <summary>The system hand cursor id.</summary>
    private const nint Hand = 32_649;

    /// <summary>The virtual key code of Shift.</summary>
    private const int ShiftKey = 0x10;

    /// <summary>The virtual key code of Control.</summary>
    private const int ControlKey = 0x11;

    /// <summary>The virtual key code of Alt.</summary>
    private const int AltKey = 0x12;

    /// <summary>The bit that says a key is down in the result of GetKeyState.</summary>
    private const int DownBit = 0x8000;

    /// <summary>The modifier bit reported for Shift.</summary>
    private const KeyModifiers ShiftBit = KeyModifiers.Shift;

    /// <summary>The modifier bit reported for Control.</summary>
    private const KeyModifiers ControlBit = KeyModifiers.Control;

    /// <summary>The modifier bit reported for Alt.</summary>
    private const KeyModifiers AltBit = KeyModifiers.Alt;

    /// <summary>The offset of the width in a BITMAPINFOHEADER.</summary>
    private const int WidthOffset = 4;

    /// <summary>The offset of the height in a BITMAPINFOHEADER.</summary>
    private const int HeightOffset = 8;

    /// <summary>The offset of the plane count in a BITMAPINFOHEADER.</summary>
    private const int PlanesOffset = 12;

    /// <summary>The offset of the bit count in a BITMAPINFOHEADER.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The bytes per pixel of the frame.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits per pixel of the frame.</summary>
    private const short BitsPerPixel = 32;

    /// <summary>The size of a BITMAPINFOHEADER in bytes.</summary>
    private const int HeaderSize = 40;

    /// <summary>Gets the system cursor id for an app cursor.</summary>
    /// <param name="cursor">The app cursor.</param>
    /// <returns>The system cursor id.</returns>
    public static nint For(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Hand => Hand,
        PointerCursor.Cross => Cross,
        PointerCursor.Text => IBeam,
        PointerCursor.Move => SizeAll,
        PointerCursor.ResizeAcross => SizeAcross,
        PointerCursor.ResizeDown => SizeDown,
        _ => Arrow,
    };

    /// <summary>Reads which modifier keys are down now.</summary>
    /// <returns>The modifier keys.</returns>
    public static KeyModifiers Modifiers()
    {
        var bits = KeyModifiers.None;
        bits |= IsDown(ShiftKey) ? ShiftBit : 0;
        bits |= IsDown(ControlKey) ? ControlBit : 0;
        bits |= IsDown(AltKey) ? AltBit : 0;
        return bits;
    }

    /// <summary>Writes a top down 32 bit BITMAPINFOHEADER.</summary>
    /// <param name="header">Receives the header, 40 bytes.</param>
    /// <param name="size">The frame size.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void WriteBitmapHeader(Span<byte> header, SurfaceSize size) => WriteBitmapHeader(header, size, size.Width * BytesPerPixel);

    /// <summary>Writes a top down 32 bit BITMAPINFOHEADER for a frame whose rows are padded to a stride.</summary>
    /// <param name="header">Receives the header, 40 bytes.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes from the start of one row to the start of the next, a multiple of four.</param>
    public static void WriteBitmapHeader(Span<byte> header, SurfaceSize size, int stride)
    {
        header[..HeaderSize].Clear();
        BinaryPrimitives.WriteInt32LittleEndian(header, HeaderSize);

        // GDI finds the next row from the bitmap's width, so the width is the stride and the copy is limited to the frame's width.
        BinaryPrimitives.WriteInt32LittleEndian(header[WidthOffset..], stride / BytesPerPixel);

        // A negative height tells GDI the first line in memory is the top line.
        BinaryPrimitives.WriteInt32LittleEndian(header[HeightOffset..], -size.Height);
        BinaryPrimitives.WriteInt16LittleEndian(header[PlanesOffset..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[BitCountOffset..], BitsPerPixel);
    }

    /// <summary>Tells whether a buffer holds a whole frame whose rows are a number of bytes apart, as GDI reads it.</summary>
    /// <param name="length">The bytes in the buffer.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes from the start of one row to the start of the next.</param>
    /// <returns><see langword="true"/> when a row holds the frame's width, a bitmap row can be that long, and every row is in the buffer.</returns>
    public static bool HoldsFrame(int length, SurfaceSize size, int stride) =>
        stride >= size.Width * BytesPerPixel && stride % BytesPerPixel == 0 && length >= (long)stride * size.Height;

    /// <summary>Tells whether a virtual key is down.</summary>
    /// <param name="key">The virtual key code.</param>
    /// <returns><see langword="true"/> when it is down.</returns>
    private static bool IsDown(int key) => (NativeMethods.GetKeyState(key) & DownBit) != 0;
}
