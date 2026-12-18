// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A stand-in for the X error handler that was in place before the platform layer's, which records the error it was given.</summary>
internal static unsafe class X11ErrorStandIns
{
    /// <summary>What the stand-in gives back, which differs from 0 so a test can tell it was called.</summary>
    internal const int Result = 7;

    /// <summary>The size of an XErrorEvent on 64-bit Linux.</summary>
    private const int ErrorEventSize = 40;

    /// <summary>Gets how many times the stand-in was called since <see cref="Reset"/>.</summary>
    internal static int Calls { get; private set; }

    /// <summary>Gets the display of the last call.</summary>
    internal static nint LastDisplay { get; private set; }

    /// <summary>Gets the error bytes of the last call.</summary>
    internal static byte[] LastError { get; private set; } = [];

    /// <summary>Gets the address of the stand-in, as <c>XSetErrorHandler</c> gives back an earlier handler.</summary>
    internal static nint Address => (nint)(delegate* unmanaged[Cdecl]<nint, byte*, int>)&Previous;

    /// <summary>Forgets earlier calls.</summary>
    internal static void Reset()
    {
        Calls = 0;
        LastDisplay = 0;
        LastError = [];
    }

    /// <summary>Takes an error as the handler that was in place before would.</summary>
    /// <param name="display">The display.</param>
    /// <param name="error">The error event.</param>
    /// <returns><see cref="Result"/>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Previous(nint display, byte* error)
    {
        Calls++;
        LastDisplay = display;
        LastError = [.. new ReadOnlySpan<byte>(error, ErrorEventSize)];
        return Result;
    }
}
