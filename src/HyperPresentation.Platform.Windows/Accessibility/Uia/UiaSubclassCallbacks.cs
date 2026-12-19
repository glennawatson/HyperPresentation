// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>The subclass procedure Windows calls for each message of a hooked window.</summary>
/// <remarks>
/// Part of the native layer: it is internal because Windows reaches the procedure only through a raw function pointer, which outside
/// code must never touch. <see cref="UiaWindowHook"/> is the public type above it. It stays unsafe because <c>UnmanagedCallersOnly</c> methods
/// are reached only through <c>&amp;Method</c>. The delegate alternative adds a marshalling stub to every window message and needs a rooted delegate.
/// </remarks>
[SupportedOSPlatform("windows")]
internal static unsafe class UiaSubclassCallbacks
{
    /// <summary>Gets the address Windows calls for each message.</summary>
    /// <returns>The address.</returns>
    internal static nint ProcedureAddress() => (nint)(delegate* unmanaged<nint, uint, nuint, nint, nuint, nuint, nint>)&SubclassProcedure;

    /// <summary>The window procedure that sees each message before the window's own.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="subclassId">The number the subclass was added with.</param>
    /// <param name="referenceData">The hook's handle.</param>
    /// <returns>The result of the message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnmanagedCallersOnly]
    private static nint SubclassProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint subclassId, nuint referenceData) =>
        UiaWindowProcedure.SubclassProcedure(window, message, wordParameter, longParameter, referenceData);
}
