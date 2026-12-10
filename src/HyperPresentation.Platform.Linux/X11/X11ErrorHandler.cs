// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Keeps the program running when the X server reports an error for a request that nobody waits for, such as a reply to a drag whose
/// source window went away. Without a handler the X library ends the whole process for any such error.
/// </summary>
internal static unsafe class X11ErrorHandler
{
    /// <summary>Installs the handler for the process. Installing it again puts the same function in place, so nothing is kept to install it once.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Install() => _ = NativeMethods.XSetErrorHandler(&Ignore);

    /// <summary>Takes an error and carries on. The window a request named is gone, which is what the sender of the request finds out for itself.</summary>
    /// <param name="display">The display.</param>
    /// <param name="error">The error event.</param>
    /// <returns>Always 0.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Ignore(nint display, byte* error)
    {
        _ = display;
        _ = error;
        return 0;
    }
}
