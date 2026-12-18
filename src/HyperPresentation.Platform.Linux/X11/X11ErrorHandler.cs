// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Keeps the program running when the X server reports an error for a request that nobody waits for, such as a reply to a drag whose
/// source window went away. Without a handler the X library ends the whole process for any such error.
/// Xlib has one error handler for the whole process and gives it no context, so the handler finds the logger of a window by its display:
/// each display carries its logger in the extension data Xlib keeps for it, which Xlib frees when the display is closed.
/// The handler that was in place before is kept in Xlib's own table of process-wide data, and gets every error on a display that
/// no window here registered, so the hosting program and other libraries keep their own behaviour on their own displays.
/// </summary>
public static partial class X11ErrorHandler
{
    /// <summary>The Xlib code of the error for a window that does not exist (BadWindow).</summary>
    public static readonly byte BadWindow = 3;

    /// <summary>The Xlib context the handler that was in place before is kept under, in the table of process-wide data.</summary>
    public static readonly int PreviousContext = 0x4850_5832;

    /// <summary>The id the process-wide data is kept under, which no window or display has.</summary>
    public static readonly nuint ProcessKey;

    /// <summary>The number the extension data of a window is found by. It is far above the numbers Xlib gives real extensions.</summary>
    public static readonly int RegistrationTag = 0x4850_5831;

    /// <summary>The size of an XErrorEvent on 64-bit Linux.</summary>
    public static readonly int ErrorEventSize = 40;

    /// <summary>The offset of the private data in an XExtData.</summary>
    /// <remarks>Internal so the native layer in <see cref="X11ErrorCallbacks"/> can read it.</remarks>
    internal const int PrivateDataOffset = 24;

    /// <summary>The Xlib context that marks the handler as in place, in the table of process-wide data.</summary>
    private const int InstalledContext = 0x4850_5833;

    /// <summary>The data kept under <see cref="InstalledContext"/>, which only has to be there.</summary>
    private const nint Installed = 1;

    /// <summary>The size of an XExtData on 64-bit Linux.</summary>
    private const int ExtDataSize = 32;

    /// <summary>The offset of the function that frees the private data in an XExtData.</summary>
    private const int FreeOffset = 16;

    /// <summary>The offset of the resource id in an XErrorEvent.</summary>
    private const int ResourceOffset = 16;

    /// <summary>The offset of the serial number in an XErrorEvent.</summary>
    private const int SerialOffset = 24;

    /// <summary>The offset of the error code in an XErrorEvent.</summary>
    private const int ErrorCodeOffset = 32;

    /// <summary>The offset of the request code in an XErrorEvent.</summary>
    private const int RequestCodeOffset = 33;

    /// <summary>The offset of the minor request code in an XErrorEvent.</summary>
    private const int MinorCodeOffset = 34;

    /// <summary>Makes the errors the server reports on a display count as a window's, reported to its logger, until the display is closed.</summary>
    /// <param name="display">The display connection of the window, which must be open.</param>
    /// <param name="logger">Where the errors on the display are reported. A display that already has a logger keeps it.</param>
    public static void Register(nint display, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        PutInPlace(display);
        var head = NativeMethods.XEHeadOfExtensionList(display);
        if (NativeMethods.XFindOnExtensionList(head, RegistrationTag) == 0)
        {
            Attach(head, logger);
        }
    }

    /// <summary>Tells whether an error is one that happens in the normal course, because a window went away before a request for it was answered.</summary>
    /// <param name="error">The error.</param>
    /// <returns><see langword="true"/> for an error for a window that does not exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsExpected(in X11ServerError error) => error.ErrorCode == BadWindow;

    /// <summary>Reads an error event.</summary>
    /// <param name="error">The XErrorEvent bytes, at least <see cref="ErrorEventSize"/> of them.</param>
    /// <returns>What the error says.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="error"/> is shorter than <see cref="ErrorEventSize"/>.</exception>
    /// <remarks>Internal: it works from Xlib's own error bytes, which only the handler that Xlib calls holds. The public type <see cref="X11ServerError"/> is what it gives.</remarks>
    internal static X11ServerError Read(ReadOnlySpan<byte> error)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(error.Length, ErrorEventSize);
        return new(
            error[ErrorCodeOffset],
            error[RequestCodeOffset],
            error[MinorCodeOffset],
            MemoryMarshal.Read<ulong>(error[ResourceOffset..]),
            MemoryMarshal.Read<ulong>(error[SerialOffset..]));
    }

    /// <summary>It reads Xlib's memory for the display it is given with no check, so a caller with a made-up display pointer would crash the process.</summary>
    /// <param name="display">The display the error came from, which must be open.</param>
    /// <param name="error">The XErrorEvent bytes.</param>
    /// <returns>What the handler returns, which Xlib ignores.</returns>
    /// <remarks>Internal: decides what to do with one error, reporting it for a window of this process or leaving it to the handler that was in place before.</remarks>
    internal static int Route(nint display, ReadOnlySpan<byte> error)
    {
        var registration = NativeMethods.XFindOnExtensionList(NativeMethods.XEHeadOfExtensionList(display), RegistrationTag);
        if (registration == 0)
        {
            return Forward(display, error);
        }

        var logger = GCHandle<ILogger>.FromIntPtr(Marshal.ReadIntPtr(registration, PrivateDataOffset)).Target;
        var seen = Read(error);
        if (IsExpected(seen))
        {
            WindowGone(logger, seen.ErrorCode, seen.RequestCode, seen.MinorCode, seen.ResourceId, seen.Serial);
        }
        else
        {
            RequestRefused(logger, seen.ErrorCode, seen.RequestCode, seen.MinorCode, seen.ResourceId, seen.Serial);
        }

        // Ending the process on an error that only one request met would lose the user's work, so the program carries on.
        return 0;
    }

    /// <summary>Reports an error for a window that is gone, which is expected.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="errorCode">The Xlib error code.</param>
    /// <param name="requestCode">The major request code.</param>
    /// <param name="minorCode">The minor request code.</param>
    /// <param name="resourceId">The id of the resource the request named.</param>
    /// <param name="serial">The serial number of the request.</param>
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Debug,
        Message = "The X server reported error {ErrorCode} for request {RequestCode}.{MinorCode} on resource {ResourceId} (serial {Serial}). The window has gone, so the request is dropped.")]
    private static partial void WindowGone(ILogger logger, byte errorCode, byte requestCode, byte minorCode, ulong resourceId, ulong serial);

    /// <summary>Reports an error the program did not expect.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="errorCode">The Xlib error code.</param>
    /// <param name="requestCode">The major request code.</param>
    /// <param name="minorCode">The minor request code.</param>
    /// <param name="resourceId">The id of the resource the request named.</param>
    /// <param name="serial">The serial number of the request.</param>
    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Error,
        Message = "The X server refused request {RequestCode}.{MinorCode} with error {ErrorCode} on resource {ResourceId} (serial {Serial}).")]
    private static partial void RequestRefused(ILogger logger, byte errorCode, byte requestCode, byte minorCode, ulong resourceId, ulong serial);

    /// <summary>Puts the handler in place for the process, once, and keeps the handler that was in place before.</summary>
    /// <param name="display">The display, which Xlib needs only to lock while it keeps data.</param>
    private static void PutInPlace(nint display)
    {
        if (NativeMethods.XFindContext(display, ProcessKey, InstalledContext, out _) == 0)
        {
            return;
        }

        var previous = NativeMethods.XSetErrorHandler(X11ErrorCallbacks.HandlerAddress());
        _ = NativeMethods.XSaveContext(display, ProcessKey, InstalledContext, Installed);

        // A second install, from a thread that raced this one, gets this handler back, which is not one to pass errors to.
        if (previous != X11ErrorCallbacks.HandlerAddress())
        {
            _ = NativeMethods.XSaveContext(display, ProcessKey, PreviousContext, previous);
        }
    }

    /// <summary>Gives a display's extension data the logger, in a block Xlib frees when it closes the display.</summary>
    /// <param name="head">The address of the display's list of extension data.</param>
    /// <param name="logger">The logger.</param>
    private static void Attach(nint head, ILogger logger)
    {
        // Xlib frees the block with free, so it comes from malloc, as AllocHGlobal does on Linux.
        var data = Marshal.AllocHGlobal(ExtDataSize);
        for (var offset = 0; offset < ExtDataSize; offset += sizeof(long))
        {
            Marshal.WriteInt64(data, offset, 0);
        }

        Marshal.WriteInt32(data, RegistrationTag);
        Marshal.WriteIntPtr(data, FreeOffset, X11ErrorCallbacks.DetachAddress());
        Marshal.WriteIntPtr(data, PrivateDataOffset, GCHandle<ILogger>.ToIntPtr(new(logger)));
        _ = NativeMethods.XAddToExtensionList(head, data);
    }

    /// <summary>Hands an error to the handler that was in place before, which the program or another library on its own display relies on.</summary>
    /// <param name="display">The display.</param>
    /// <param name="error">The XErrorEvent bytes.</param>
    /// <returns>What that handler returns, or 0 when there was none.</returns>
    private static int Forward(nint display, ReadOnlySpan<byte> error) =>
        NativeMethods.XFindContext(display, ProcessKey, PreviousContext, out var previous) != 0 || previous == 0
            ? 0
            : X11ErrorCallbacks.CallPrevious(display, previous, error);
}
