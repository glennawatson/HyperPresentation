// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Reads what an input method is composing.</summary>
internal static class Win32Composition
{
    /// <summary>The GCS_CURSORPOS index: the cursor in the text being built.</summary>
    private const uint CursorPosition = 0x0080;

    /// <summary>The calls IMM32 answers.</summary>
    private static readonly Win32CompositionCalls Imm32 = new(NativeMethods.ImmGetContext, NativeMethods.ImmGetCompositionString, NativeMethods.ImmReleaseContext);

    /// <summary>Reads the cursor place in the composition string.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The place in characters, or -1.</returns>
    [SupportedOSPlatform("windows")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ReadCursor(nint window) => ReadCursor(window, Imm32);

    /// <summary>Reads the cursor place through the given calls.</summary>
    /// <param name="window">The window.</param>
    /// <param name="calls">The input context calls.</param>
    /// <returns>The place in characters, or -1.</returns>
    internal static int ReadCursor(nint window, Win32CompositionCalls calls)
    {
        var context = calls.GetContext(window);
        if (context == 0)
        {
            return -1;
        }

        var cursor = calls.Read(context, CursorPosition, default, 0);
        _ = calls.Release(window, context);
        return cursor;
    }

    /// <summary>Reads a composition string of a window through the given calls.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">Which string.</param>
    /// <param name="calls">The input context calls.</param>
    /// <returns>The string, or <see langword="null"/>.</returns>
    internal static string? ReadString(nint window, uint index, Win32CompositionCalls calls)
    {
        var context = calls.GetContext(window);
        if (context == 0)
        {
            return null;
        }

        var bytes = calls.Read(context, index, default, 0);
        string? text = null;
        if (bytes > 0)
        {
            var buffer = ArrayPool<byte>.Shared.Rent(bytes);
            var written = calls.Read(context, index, buffer, (uint)bytes);

            // A failed read gives a negative count, which reads as no text.
            text = new(MemoryMarshal.Cast<byte, char>(buffer.AsSpan(0, Math.Max(0, written))));
            ArrayPool<byte>.Shared.Return(buffer);
        }

        _ = calls.Release(window, context);
        return text;
    }

    /// <summary>Reads a composition string of a window through IMM32.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">Which string.</param>
    /// <returns>The string, or <see langword="null"/>.</returns>
    [SupportedOSPlatform("windows")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string? ReadString(nint window, uint index) => ReadString(window, index, Imm32);
}
