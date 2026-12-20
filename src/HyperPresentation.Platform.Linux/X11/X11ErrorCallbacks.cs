// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The functions Xlib calls back into.</summary>
/// <remarks>
/// Part of the native layer: it is internal because Xlib reaches these only through raw function pointers and raw error addresses,
/// which outside code must never touch. <see cref="X11ErrorHandler"/> is the public type above it. It stays unsafe because
/// <c>UnmanagedCallersOnly</c> methods are reached only through <c>&amp;Method</c>. A delegate would add a marshalling stub, which this layer avoids.
/// </remarks>
internal static unsafe class X11ErrorCallbacks
{
    /// <summary>Gets the address Xlib calls with each error.</summary>
    /// <returns>The address.</returns>
    internal static nint HandlerAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, byte*, int>)&Handle;

    /// <summary>Gets the address Xlib calls when it frees the extension data of a closed display.</summary>
    /// <returns>The address.</returns>
    internal static nint DetachAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, int>)&Detach;

    /// <summary>Takes an error from Xlib and routes it.</summary>
    /// <param name="display">The display.</param>
    /// <param name="error">The error event.</param>
    /// <returns>What <see cref="X11ErrorHandler.Route"/> returns, which Xlib ignores.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Handle(nint display, byte* error)
    {
        ReadOnlySpan<byte> event_ = new(error, X11ErrorHandler.ErrorEventSize);
        return X11ErrorHandler.Route(display, event_);
    }

    /// <summary>Takes the logger back when Xlib frees the extension data of a closed display.</summary>
    /// <param name="data">The XExtData, which Xlib frees itself after this call.</param>
    /// <returns>Always 0.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Detach(nint data)
    {
        GCHandle<ILogger>.FromIntPtr(Marshal.ReadIntPtr(data, X11ErrorHandler.PrivateDataOffset)).Dispose();
        return 0;
    }
}
