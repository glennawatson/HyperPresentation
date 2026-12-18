// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Writes and reads the RECONVERTSTRING an input method exchanges text around the cursor in: eight numbers and then the text.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Reconversion
{
    /// <summary>The bytes of the numbers before the text.</summary>
    private const int HeaderBytes = 32;

    /// <summary>Where the structure's version is, which is 0.</summary>
    private const int VersionAt = 4;

    /// <summary>Where the text's length in characters is.</summary>
    private const int LengthAt = 8;

    /// <summary>Where the text's place in the structure, in bytes, is.</summary>
    private const int OffsetAt = 12;

    /// <summary>Where the length of the text being composed again is.</summary>
    private const int ComposedLengthAt = 16;

    /// <summary>Where the place of the text being composed again, in bytes from the text's start, is.</summary>
    private const int ComposedOffsetAt = 20;

    /// <summary>Where the length of the target of the conversion is.</summary>
    private const int TargetLengthAt = 24;

    /// <summary>Where the place of the target of the conversion is.</summary>
    private const int TargetOffsetAt = 28;

    /// <summary>Writes the text around the cursor.</summary>
    /// <param name="data">The buffer, whose first number is its size in bytes; 0 asks for the size needed.</param>
    /// <param name="part">The text, and the cursor and anchor in it.</param>
    /// <param name="reconvert">Whether the selection is offered to be composed again, rather than the cursor alone.</param>
    /// <returns>The bytes the structure takes, or 0 when the buffer is too small for it.</returns>
    public static int Write(nint data, in SurroundingWindow part, bool reconvert)
    {
        var text = part.Text ?? string.Empty;
        var size = HeaderBytes + ((text.Length + 1) * sizeof(char));
        if (data == 0)
        {
            return size;
        }

        if (Marshal.ReadInt32(data) < size)
        {
            return 0;
        }

        var cursor = Math.Clamp(part.Cursor, 0, text.Length);
        var anchor = Math.Clamp(part.Anchor, 0, text.Length);
        var start = reconvert ? Math.Min(cursor, anchor) : cursor;
        var length = reconvert ? Math.Abs(cursor - anchor) : 0;
        Marshal.WriteInt32(data, VersionAt, 0);
        Marshal.WriteInt32(data, LengthAt, text.Length);
        Marshal.WriteInt32(data, OffsetAt, HeaderBytes);
        Marshal.WriteInt32(data, ComposedLengthAt, length);
        Marshal.WriteInt32(data, ComposedOffsetAt, start * sizeof(char));
        Marshal.WriteInt32(data, TargetLengthAt, length);
        Marshal.WriteInt32(data, TargetOffsetAt, start * sizeof(char));
        for (var i = 0; i < text.Length; i++)
        {
            Marshal.WriteInt16(data, HeaderBytes + (i * sizeof(char)), text[i]);
        }

        Marshal.WriteInt16(data, HeaderBytes + (text.Length * sizeof(char)), '\0');
        return size;
    }

    /// <summary>Reads the range the input method is about to compose again.</summary>
    /// <param name="data">The structure, or 0.</param>
    /// <param name="textLength">The length of the text it was given.</param>
    /// <param name="range">The range, in characters of that text.</param>
    /// <returns><see langword="true"/> when the range lies within the text.</returns>
    public static bool TryReadRange(nint data, int textLength, out SurroundingRange range)
    {
        range = default;
        if (data == 0)
        {
            return false;
        }

        var offset = Marshal.ReadInt32(data, ComposedOffsetAt);
        var length = Marshal.ReadInt32(data, ComposedLengthAt);
        var start = offset / sizeof(char);
        if (offset < 0 || length < 0 || start > textLength || length > textLength - start)
        {
            return false;
        }

        range = new(start, length);
        return true;
    }
}
