// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using Win32Native = HyperPresentation.Platform.Windows.Win32.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Global memory calls for the clipboard with one of them refusing, as Windows does when it runs out of memory.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class Win32ClipboardStandIns
{
    /// <summary>Gets memory calls that allocate nothing.</summary>
    /// <returns>The calls.</returns>
    internal static Win32ClipboardMemory NoMemory() => new(&RefuseAlloc, &Win32Native.GlobalLock);

    /// <summary>Gets memory calls that allocate but cannot lock.</summary>
    /// <returns>The calls.</returns>
    internal static Win32ClipboardMemory NoLock() => new(&Win32Native.GlobalAlloc, &RefuseLock);

    /// <summary>Refuses an allocation.</summary>
    /// <param name="flags">The allocation flags.</param>
    /// <param name="bytes">The size.</param>
    /// <returns>No memory.</returns>
    private static nint RefuseAlloc(uint flags, nuint bytes) => 0;

    /// <summary>Refuses to lock memory.</summary>
    /// <param name="memory">The memory.</param>
    /// <returns>No address.</returns>
    private static byte* RefuseLock(nint memory) => null;
}
