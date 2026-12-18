// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads settings from the X resource text desktops keep on the root window, which they rewrite when the user changes a setting.</summary>
public static class X11Resources
{
    /// <summary>The longest line handed to Xlib's parser.</summary>
    private const int MostSafeLine = 256;

    /// <summary>The bytes a line handed to Xlib's parser may hold: a tab and printable ASCII, without the backslash that escapes.</summary>
    private static readonly SearchValues<byte> PlainBytes = SearchValues.Create("\t !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~"u8);

    /// <summary>Gets the name of the resource that holds the dots per inch of the display.</summary>
    private static ReadOnlySpan<byte> DpiName => "Xft.dpi:"u8;

    /// <summary>Finds the dots per inch the desktop set.</summary>
    /// <param name="resources">The resource text: one setting a line, as <c>name:</c>, white space and the value.</param>
    /// <returns>The dots per inch, or 0 when the text sets none.</returns>
    public static double ReadDpi(ReadOnlySpan<byte> resources)
    {
        while (!resources.IsEmpty)
        {
            var line = TakeLine(ref resources);
            if (!line.StartsWith(DpiName))
            {
                continue;
            }

            var value = line[DpiName.Length..].Trim(" \t\r"u8);
            return Utf8Parser.TryParse(value, out double dpi, out _) ? dpi : 0;
        }

        return 0;
    }

    /// <summary>Gets the resource text the display was opened with, without asking the server or Xlib's parser.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The text, owned by Xlib; empty when the desktop set none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static unsafe ReadOnlySpan<byte> TextOf(nint display) =>
        MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)NativeMethods.XResourceManagerString(display));

    /// <summary>
    /// Gives the display a settings database built from the lines <see cref="Safe"/> keeps. Xlib would otherwise parse the
    /// whole text the first time anything, such as the cursor library, asks for a setting. Its parser reads past the end of
    /// some text, such as a comment line that is not ASCII, and follows <c>#include</c> lines to read files.
    /// </summary>
    /// <param name="display">The display.</param>
    /// <param name="resources">The desktop's resource text.</param>
    /// <returns>The database, to remove before the display closes.</returns>
    internal static nint Install(nint display, ReadOnlySpan<byte> resources)
    {
        NativeMethods.XrmInitialize();
        var database = NativeMethods.XrmGetStringDatabase(Safe(resources));
        NativeMethods.XrmSetDatabase(display, database);
        return database;
    }

    /// <summary>Takes the database from the display and frees it.</summary>
    /// <param name="display">The display.</param>
    /// <param name="database">The database.</param>
    internal static void Remove(nint display, nint database)
    {
        NativeMethods.XrmSetDatabase(display, 0);
        NativeMethods.XrmDestroyDatabase(database);
    }

    /// <summary>Keeps the settings Xlib and the cursor library ask for, whose lines are short printable ASCII.</summary>
    /// <param name="resources">The desktop's resource text.</param>
    /// <returns>The kept lines, with a terminator.</returns>
    internal static byte[] Safe(ReadOnlySpan<byte> resources)
    {
        var kept = new byte[resources.Length + 1 + 1];
        var length = 0;
        while (!resources.IsEmpty)
        {
            var line = TakeLine(ref resources);
            if (line.Length > MostSafeLine || !IsAsked(line) || line.ContainsAnyExcept(PlainBytes))
            {
                continue;
            }

            line.CopyTo(kept.AsSpan(length));
            length += line.Length;
            kept[length] = (byte)'\n';
            length++;
        }

        return kept[..(length + 1)];
    }

    /// <summary>Gets whether a line sets one of the settings that are asked for.</summary>
    /// <param name="line">The line.</param>
    /// <returns>True when it does.</returns>
    private static bool IsAsked(ReadOnlySpan<byte> line) =>
        line.StartsWith(DpiName) || line.StartsWith("Xcursor.theme:"u8) || line.StartsWith("Xcursor.theme_core:"u8) || line.StartsWith("Xcursor.size:"u8);

    /// <summary>Takes the first line off the text.</summary>
    /// <param name="text">The text, which keeps what follows the line.</param>
    /// <returns>The line, without its end.</returns>
    private static ReadOnlySpan<byte> TakeLine(ref ReadOnlySpan<byte> text)
    {
        var end = text.IndexOf((byte)'\n');
        var line = end < 0 ? text : text[..end];
        text = end < 0 ? default : text[(end + 1)..];
        return line;
    }
}
