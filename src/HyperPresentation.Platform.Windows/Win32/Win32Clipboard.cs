// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Puts text on the Windows clipboard.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Clipboard
{
    /// <summary>The clipboard format of UTF-16 text.</summary>
    private const uint UnicodeText = 13;

    /// <summary>The allocation flag of memory the system may move, which the clipboard requires.</summary>
    private const uint Movable = 2;

    /// <summary>
    /// How long a refused open is tried again before the clipboard is given up as held by another program. A second matches what WinForms
    /// allows (ten tries, a tenth of a second apart), because a busy machine can starve the program that holds it for longer than a few milliseconds.
    /// </summary>
    private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Reads the text on the clipboard.</summary>
    /// <param name="window">The window that reads the clipboard.</param>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds no text or another application holds it open.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? GetText(nint window) => GetText(window, Win32ClipboardMemory.Native());

    /// <summary>Reads the text on the clipboard through given memory calls.</summary>
    /// <param name="window">The window that reads the clipboard.</param>
    /// <param name="memory">The global memory calls.</param>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds no text, another application holds it open, or its memory cannot be locked.</returns>
    public static string? GetText(nint window, Win32ClipboardMemory memory)
    {
        if (!Open(window))
        {
            return null;
        }

        string? text = null;
        var data = NativeMethods.GetClipboardData(UnicodeText);
        if (data != 0)
        {
            var characters = memory.Lock(data);
            text = characters == 0 ? null : TextWithin(characters, NativeMethods.GlobalSize(data));
            _ = NativeMethods.GlobalUnlock(data);
        }

        _ = NativeMethods.CloseClipboard();
        return text;
    }

    /// <summary>Replaces what is on the clipboard with text.</summary>
    /// <param name="window">The window that sets the clipboard.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the clipboard took the text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetText(nint window, string text) => SetText(window, text, Win32ClipboardMemory.Native());

    /// <summary>Replaces what is on the clipboard with text, through given memory calls.</summary>
    /// <param name="window">The window that sets the clipboard.</param>
    /// <param name="text">The text.</param>
    /// <param name="memory">The global memory calls.</param>
    /// <returns><see langword="true"/> when the clipboard took the text.</returns>
    public static bool SetText(nint window, string text, Win32ClipboardMemory memory)
    {
        // The clipboard wants the text with its terminator, in memory it can take over.
        var bytes = (nuint)((text.Length + 1) * sizeof(char));
        var data = memory.Alloc(Movable, bytes);
        if (data == 0)
        {
            return false;
        }

        var target = memory.Lock(data);
        if (target == 0)
        {
            _ = NativeMethods.GlobalFree(data);
            return false;
        }

        // Marshal.Copy takes an array, so the text goes through a pooled one.
        var characters = ArrayPool<char>.Shared.Rent(text.Length + 1);
        text.CopyTo(characters);
        characters[text.Length] = '\0';
        Marshal.Copy(characters, 0, target, text.Length + 1);
        ArrayPool<char>.Shared.Return(characters);
        _ = NativeMethods.GlobalUnlock(data);
        if (!Open(window))
        {
            // Another application held the clipboard for the whole wait.
            _ = NativeMethods.GlobalFree(data);
            return false;
        }

        _ = NativeMethods.EmptyClipboard();
        var placed = NativeMethods.SetClipboardData(UnicodeText, data);
        _ = NativeMethods.CloseClipboard();
        return Taken(placed, data);
    }

    /// <summary>Gets the clipboard format number of a registered format, such as PNG.</summary>
    /// <param name="name">The format's name.</param>
    /// <returns>The number, or 0 when the system could not register it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Registered(string name) => NativeMethods.RegisterClipboardFormat(name);

    /// <summary>Replaces what is on the clipboard with data of one or more formats.</summary>
    /// <param name="window">The window that sets the clipboard.</param>
    /// <param name="items">The formats and their bytes.</param>
    /// <returns><see langword="true"/> when the clipboard took every format.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool SetData(nint window, ReadOnlySpan<Win32ClipboardItem> items) => SetData(window, items, Win32ClipboardMemory.Native());

    /// <summary>Reads the bytes of one format on the clipboard.</summary>
    /// <param name="window">The window that reads the clipboard.</param>
    /// <param name="format">The format number.</param>
    /// <returns>The bytes, or <see langword="null"/> when the clipboard holds no such format.</returns>
    public static byte[]? GetData(nint window, uint format)
    {
        if (format == 0 || !Open(window))
        {
            return null;
        }

        var handle = NativeMethods.GetClipboardData(format);
        var bytes = handle == 0 ? null : Win32GlobalMemory.Read(handle);
        _ = NativeMethods.CloseClipboard();
        return bytes;
    }

    /// <summary>Tells whether the clipboard took the data, freeing the memory when it did not.</summary>
    /// <param name="placed">What <c>SetClipboardData</c> returned: the data, or 0 when it refused it.</param>
    /// <param name="data">The global memory holding the text.</param>
    /// <returns><see langword="true"/> when the clipboard took the data.</returns>
    public static bool Taken(nint placed, nint data)
    {
        if (placed != 0)
        {
            return true;
        }

        // The system only owns the memory once it has taken the data.
        _ = NativeMethods.GlobalFree(data);
        return false;
    }

    /// <summary>Replaces what is on the clipboard with data of one or more formats, in memory the caller's calls make.</summary>
    /// <param name="window">The window that sets the clipboard.</param>
    /// <param name="items">The formats and their bytes.</param>
    /// <param name="memory">The calls that make and lock memory.</param>
    /// <returns><see langword="true"/> when the clipboard took every format.</returns>
    internal static bool SetData(nint window, ReadOnlySpan<Win32ClipboardItem> items, Win32ClipboardMemory memory)
    {
        if (!Open(window))
        {
            return false;
        }

        _ = NativeMethods.EmptyClipboard();
        var taken = true;
        foreach (var item in items)
        {
            var data = Win32GlobalMemory.Copy(item.Data, memory);
            taken = data != 0 && Taken(NativeMethods.SetClipboardData(item.Format, data), data) && taken;
        }

        _ = NativeMethods.CloseClipboard();
        return taken;
    }

    /// <summary>Reads text out of a block of memory, going no further than the block when another program left the terminator off.</summary>
    /// <param name="characters">Where the block starts.</param>
    /// <param name="bytes">The size of the block.</param>
    /// <returns>The text up to its terminator, or all the block holds.</returns>
    internal static string TextWithin(nint characters, nuint bytes)
    {
        var held = Marshal.PtrToStringUni(characters, (int)Math.Min(bytes / sizeof(char), int.MaxValue));
        var end = held.IndexOf((char)0, StringComparison.Ordinal);
        return end < 0 ? held : held[..end];
    }

    /// <summary>
    /// Opens the clipboard. Only one program can hold it open at a time, and clipboard managers and history features hold it for a few
    /// milliseconds after every change, so a refusal is tried again until the wait runs out, as the Windows documentation advises.
    /// </summary>
    /// <param name="window">The window that opens the clipboard.</param>
    /// <returns><see langword="true"/> when the clipboard was opened, and the caller must close it.</returns>
    private static bool Open(nint window)
    {
        var started = Stopwatch.GetTimestamp();
        var wait = default(SpinWait);
        while (NativeMethods.OpenClipboard(window) == 0)
        {
            if (Stopwatch.GetElapsedTime(started) >= OpenTimeout)
            {
                return false;
            }

            wait.SpinOnce();
        }

        return true;
    }
}
