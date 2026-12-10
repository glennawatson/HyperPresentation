// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>
/// The global memory calls the clipboard makes, passed in so a test can make them fail as Windows does when it runs out of memory.
/// </summary>
/// <param name="alloc">GlobalAlloc.</param>
/// <param name="lockMemory">GlobalLock.</param>
[SupportedOSPlatform("windows")]
[DebuggerDisplay("Win32ClipboardMemory")]
internal sealed unsafe class Win32ClipboardMemory(delegate*<uint, nuint, nint> alloc, delegate*<nint, byte*> lockMemory)
{
    /// <summary>Gets the calls that go to Windows.</summary>
    /// <returns>The calls.</returns>
    internal static Win32ClipboardMemory Native() => new(&NativeMethods.GlobalAlloc, &NativeMethods.GlobalLock);

    /// <summary>Allocates global memory.</summary>
    /// <param name="flags">The allocation flags.</param>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The memory, or 0 when Windows has none to give.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal nint Alloc(uint flags, nuint bytes) => alloc(flags, bytes);

    /// <summary>Locks global memory so it can be read or written.</summary>
    /// <param name="memory">The memory.</param>
    /// <returns>Its address, or <see langword="null"/> when it cannot be locked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte* Lock(nint memory) => lockMemory(memory);
}
