// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The functions Xlib calls back into, and the call to the error handler that was in place before.</summary>
/// <remarks>
/// Part of the native layer: it is internal because Xlib reaches these only through raw function pointers and raw error addresses,
/// which outside code must never touch. <see cref="X11ErrorHandler"/> is the public type above it. It stays unsafe because
/// <c>UnmanagedCallersOnly</c> methods are reached only through <c>&amp;Method</c>, and the earlier handler can be called only through a
/// function pointer. A delegate would add a marshalling stub, which this layer avoids.
/// </remarks>
internal static unsafe class X11ErrorCallbacks
{
    /// <summary>Gets the address Xlib calls with each error.</summary>
    /// <returns>The address.</returns>
    internal static nint HandlerAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, byte*, int>)&Handle;

    /// <summary>Gets the address Xlib calls when it frees the extension data of a closed display.</summary>
    /// <returns>The address.</returns>
    internal static nint DetachAddress() => (nint)(delegate* unmanaged[Cdecl]<nint, int>)&Detach;

    /// <summary>Hands an error to the handler that was in place before, which the program or another library on its own display relies on.</summary>
    /// <param name="display">The display.</param>
    /// <param name="previous">The address of the earlier handler.</param>
    /// <param name="error">The XErrorEvent bytes.</param>
    /// <returns>What that handler returns.</returns>
    internal static int CallPrevious(nint display, nint previous, ReadOnlySpan<byte> error)
    {
        fixed (byte* pointer = error)
        {
            return ((delegate* unmanaged[Cdecl]<nint, byte*, int>)previous)(display, pointer);
        }
    }

    /// <summary>Takes an error from Xlib and routes it.</summary>
    /// <param name="display">The display.</param>
    /// <param name="error">The error event.</param>
    /// <returns>Always what the handler for the display's window or the handler before it returns.</returns>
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
