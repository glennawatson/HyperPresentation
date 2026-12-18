// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The functions Xlib calls as the preedit callbacks of an input context.</summary>
/// <remarks>
/// Part of the native layer: it is internal because Xlib reaches the callbacks only through raw function pointers. It stays unsafe because
/// <c>UnmanagedCallersOnly</c> methods are reached only through <c>&amp;Method</c>, and a <c>[LibraryImport]</c> only calls out. The
/// client data of each callback is the handle of the <see cref="X11Preedit"/>.
/// </remarks>
internal static unsafe class X11PreeditCallbacks
{
    /// <summary>The longest preedit the client takes: no limit.</summary>
    private const int NoLimit = -1;

    /// <summary>Gets the address of the start callback.</summary>
    /// <returns>The address.</returns>
    internal static nint StartAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, int>)&Start;

    /// <summary>Gets the address of the done callback.</summary>
    /// <returns>The address.</returns>
    internal static nint DoneAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&Done;

    /// <summary>Gets the address of the draw callback.</summary>
    /// <returns>The address.</returns>
    internal static nint DrawAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&Draw;

    /// <summary>Gets the address of the caret callback.</summary>
    /// <returns>The address.</returns>
    internal static nint CaretAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&Caret;

    /// <summary>Finds the preedit of a callback's client data.</summary>
    /// <param name="clientData">The handle.</param>
    /// <returns>The preedit.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static X11Preedit Of(nint clientData) => GCHandle<X11Preedit>.FromIntPtr(clientData).Target;

    /// <summary>The body of the start callback.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="clientData">The preedit's handle.</param>
    /// <param name="callData">Unused.</param>
    /// <returns>The longest preedit taken.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Start(nint context, nint clientData, nint callData)
    {
        Of(clientData).Reset();
        return NoLimit;
    }

    /// <summary>The body of the done callback.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="clientData">The preedit's handle.</param>
    /// <param name="callData">Unused.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Done(nint context, nint clientData, nint callData) => Of(clientData).Reset();

    /// <summary>The body of the draw callback.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="clientData">The preedit's handle.</param>
    /// <param name="callData">An XIMPreeditDrawCallbackStruct.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Draw(nint context, nint clientData, nint callData) => Of(clientData).Draw(callData);

    /// <summary>The body of the caret callback.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="clientData">The preedit's handle.</param>
    /// <param name="callData">An XIMPreeditCaretCallbackStruct.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Caret(nint context, nint clientData, nint callData) => Of(clientData).Move(callData);
}
