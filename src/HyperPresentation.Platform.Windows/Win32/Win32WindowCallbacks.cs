// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The window procedure Windows calls for each message of a <see cref="Win32Window"/>.</summary>
/// <remarks>
/// Part of the native layer: it is internal because Windows reaches the procedure only through a raw function pointer, which outside
/// code must never touch. <see cref="Win32Window"/> is the public type above it. It stays unsafe because <c>UnmanagedCallersOnly</c> methods
/// are reached only through <c>&amp;Method</c>. The delegate alternative adds a marshalling stub to every window message and needs a rooted delegate.
/// </remarks>
[SupportedOSPlatform("windows")]
internal static unsafe class Win32WindowCallbacks
{
    /// <summary>Gets the address Windows calls for each message.</summary>
    /// <returns>The address.</returns>
    internal static nint ProcedureAddress() => (nint)(delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nint>)&WindowProcedure;

    /// <summary>The window procedure shared by every window of the class.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The result for the message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WindowProcedure(nint window, uint message, nuint primary, nint secondary) =>
        Win32WindowClass.WindowProcedure(window, message, primary, secondary);
}
