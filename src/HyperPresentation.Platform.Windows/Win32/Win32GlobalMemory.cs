// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Copies bytes to and from the movable global memory the clipboard and drag data travel in.</summary>
[SupportedOSPlatform("windows")]
internal static class Win32GlobalMemory
{
    /// <summary>The allocation flag of memory the system may move, which the clipboard requires.</summary>
    private const uint Movable = 2;

    /// <summary>Makes movable memory holding a copy of some bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The memory handle, which the caller owns, or 0 when there is no memory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint Copy(byte[] data) => Copy(data, Win32ClipboardMemory.Native());

    /// <summary>Makes movable memory holding a copy of some bytes, taking the memory from the caller's calls.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="memory">The calls that make and lock memory.</param>
    /// <returns>The memory handle, which the caller owns, or 0 when there is no memory.</returns>
    internal static nint Copy(byte[] data, Win32ClipboardMemory memory)
    {
        var handle = memory.Alloc(Movable, (nuint)Math.Max(1, data.Length));
        if (handle == 0)
        {
            return 0;
        }

        var target = memory.Lock(handle);
        if (target == 0)
        {
            _ = NativeMethods.GlobalFree(handle);
            return 0;
        }

        Marshal.Copy(data, 0, target, data.Length);
        _ = NativeMethods.GlobalUnlock(handle);
        return handle;
    }

    /// <summary>Frees memory that was never handed to the system.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns><see langword="true"/> when it was freed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Free(nint handle) => NativeMethods.GlobalFree(handle) == 0;

    /// <summary>Copies the bytes out of a global memory handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The bytes, or <see langword="null"/> when the memory cannot be locked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte[]? Read(nint handle) => Read(handle, Win32ClipboardMemory.Native());

    /// <summary>Copies the bytes out of a global memory handle, locking it with the caller's call.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="memory">The calls that lock memory.</param>
    /// <returns>The bytes, or <see langword="null"/> when the memory cannot be locked.</returns>
    internal static byte[]? Read(nint handle, Win32ClipboardMemory memory)
    {
        var size = NativeMethods.GlobalSize(handle);
        if (size == 0 || size > int.MaxValue)
        {
            return null;
        }

        var source = memory.Lock(handle);
        if (source == 0)
        {
            return null;
        }

        var bytes = new byte[(int)size];
        Marshal.Copy(source, bytes, 0, bytes.Length);
        _ = NativeMethods.GlobalUnlock(handle);
        return bytes;
    }
}
