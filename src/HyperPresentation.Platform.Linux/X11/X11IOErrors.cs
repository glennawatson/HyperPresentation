// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Keeps the program alive when a connection to an X server breaks. libX11 calls a process-wide handler and then a handler of the
/// display, and ends the process when either of its own defaults runs, so both are replaced.
/// </summary>
internal static unsafe class X11IOErrors
{
    /// <summary>The context under which a display is marked as one whose loss is taken here.</summary>
    private const int WatchedContext = 0x4850_5834;

    /// <summary>The bytes of an XEvent.</summary>
    private const int EventSize = 192;

    /// <summary>The XEvent type of a client message.</summary>
    private const int ClientMessage = 33;

    /// <summary>The XEvent type of a selection answer.</summary>
    private const int SelectionNotify = 31;

    /// <summary>Where a selection answer holds the window that asked.</summary>
    private const int RequestorOffset = 32;

    /// <summary>How many ids after the window are answered for a call on a lost connection.</summary>
    private const int LaterIds = 64;

    /// <summary>Where a client message holds its window.</summary>
    private const int WindowOffset = 32;

    /// <summary>Where a client message holds the atom of its type.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>Where a client message holds the size of its items.</summary>
    private const int FormatOffset = 48;

    /// <summary>Where a client message holds its second value.</summary>
    private const int SecondValueOffset = 64;

    /// <summary>The size in bits of the items of the message.</summary>
    private const int Format = 32;

    /// <summary>The handler that was in place before, for displays that are not watched.</summary>
    private static nint _previous;

    /// <summary>Whether this thread is inside the call that opens a display, which cannot yet be told what to do when it breaks.</summary>
    [ThreadStatic]
    private static bool _opening;

    /// <summary>
    /// Opens a display whose loss never ends the process. Xlib asks the server questions while it opens one, and ends the process if the
    /// server goes then unless its report never returns, so such a thread is kept for good. Callers open on a thread of their own.
    /// </summary>
    /// <param name="open">Opens the display, returning 0 when the server cannot be reached.</param>
    /// <returns>The display, or 0.</returns>
    internal static nint Open(Func<nint> open)
    {
        InstallHandler();
        _opening = true;
        var display = open();
        _opening = false;
        if (display != 0)
        {
            // A display that nothing watches yet, or any more, is only marked lost by Xlib.
            _ = NativeMethods.XSaveContext(display, X11ErrorHandler.ProcessKey, WatchedContext, 1);
            NativeMethods.XSetIOErrorExitHandler(display, (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnLost, 0);
        }

        return display;
    }

    /// <summary>Takes over what happens when a display's connection breaks.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window of the client the display is for.</param>
    /// <param name="link">Told when the connection is lost.</param>
    /// <param name="inputMessage">The atom of the message an input method call waits for.</param>
    /// <param name="connectMessage">The atom of the message a call that connects waits for.</param>
    /// <param name="noReply">An atom that names no property, which makes such a call fail.</param>
    /// <returns>What the handlers hold, for <see cref="Release"/>.</returns>
    internal static nint Watch(nint display, nint window, X11Link link, nint inputMessage, nint connectMessage, nint noReply)
    {
        InstallHandler();
        _ = NativeMethods.XSaveContext(display, X11ErrorHandler.ProcessKey, WatchedContext, 1);

        // The handle is released once the display is closed. A display that cannot be closed keeps it.
        var watched = GCHandle<Watched>.ToIntPtr(new(new(link, window, inputMessage, connectMessage, noReply)));
        NativeMethods.XSetIOErrorExitHandler(display, (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnExit, watched);
        return watched;
    }

    /// <summary>Releases what the handlers of a closed display held.</summary>
    /// <param name="watched">What <see cref="Watch"/> gave.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Release(nint watched) => GCHandle<Watched>.FromIntPtr(watched).Dispose();

    /// <summary>Writes the message that makes a waiting input method call give up.</summary>
    /// <param name="xevent">The XEvent to write, cleared.</param>
    /// <param name="window">The window it is for.</param>
    /// <param name="messageType">The atom of the message the call waits for.</param>
    /// <param name="noReply">An atom that names no property.</param>
    internal static void WriteRefusal(Span<byte> xevent, nint window, nint messageType, nint noReply)
    {
        xevent.Clear();
        MemoryMarshal.Write(xevent, ClientMessage);
        MemoryMarshal.Write(xevent[WindowOffset..], window);
        MemoryMarshal.Write(xevent[MessageTypeOffset..], messageType);
        MemoryMarshal.Write(xevent[FormatOffset..], Format);
        MemoryMarshal.Write(xevent[SecondValueOffset..], noReply);
    }

    /// <summary>Writes the answer a selection owner gives when it has nothing.</summary>
    /// <param name="xevent">The XEvent to write, cleared.</param>
    /// <param name="requestor">The window that asked.</param>
    internal static void WriteNoSelection(Span<byte> xevent, nint requestor)
    {
        xevent.Clear();
        MemoryMarshal.Write(xevent, SelectionNotify);
        MemoryMarshal.Write(xevent[RequestorOffset..], requestor);
    }

    /// <summary>
    /// Leaves the refusal as the only event queued. An input method call waits in XIfEvent, which spins for good on a lost connection,
    /// and emptying the queue before putting one event back hands it the event it waits for, at a place it looks again.
    /// </summary>
    /// <param name="display">The lost display, whose queue is read no further from the server.</param>
    /// <param name="window">The window of the client.</param>
    /// <param name="inputMessage">The atom of the message the call waits for.</param>
    /// <param name="connectMessage">The atom of the message a call that connects waits for.</param>
    /// <param name="noReply">An atom that names no property.</param>
    internal static void QueueRefusal(nint display, nint window, nint inputMessage, nint connectMessage, nint noReply)
    {
        Span<byte> xevent = stackalloc byte[EventSize];
        while (NativeMethods.XQLength(display) > 0)
        {
            _ = NativeMethods.XNextEvent(display, xevent);
        }

        // Before it connects, a call waits for an answer to a window Xlib made and never names, numbered after the client's own.
        for (var after = 1; after <= LaterIds; after++)
        {
            WriteNoSelection(xevent, window + after);
            _ = NativeMethods.XPutBackEvent(display, xevent);
        }

        WriteRefusal(xevent, 0, connectMessage, noReply);
        _ = NativeMethods.XPutBackEvent(display, xevent);
        WriteRefusal(xevent, 0, inputMessage, noReply);
        _ = NativeMethods.XPutBackEvent(display, xevent);
    }

    /// <summary>Puts the process-wide report of a broken connection in place.</summary>
    private static void InstallHandler()
    {
        var handler = (nint)(delegate* unmanaged[Cdecl]<nint, int>)&OnError;
        var previous = NativeMethods.XSetIOErrorHandler(handler);
        if (previous != handler)
        {
            _previous = previous;
        }
    }

    /// <summary>Takes the process-wide report of a broken connection.</summary>
    /// <param name="display">The display.</param>
    /// <returns>Zero.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int OnError(nint display)
    {
        ParkWhile(_opening);
        return NativeMethods.XFindContext(display, X11ErrorHandler.ProcessKey, WatchedContext, out _) == 0
            ? 0
            : ((delegate* unmanaged[Cdecl]<nint, int>)_previous)(display);
    }

    /// <summary>Keeps a thread for good when a display is being opened. Returning from the report would end the process, and nothing the caller holds needs the thread.</summary>
    /// <param name="opening">Whether a display is being opened.</param>
    [ExcludeFromCodeCoverage(Justification = "When it parks it never returns, so the end of the method is never counted as run.")]
    private static void ParkWhile(bool opening)
    {
        if (opening)
        {
            Thread.CurrentThread.Join();
        }
    }

    /// <summary>Takes the loss of a display that nothing watches, in place of ending the process.</summary>
    /// <param name="display">The display.</param>
    /// <param name="data">Unused.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnLost(nint display, nint data)
    {
        // Returning keeps the process alive. Xlib never empties a lost display's buffer, so few more requests may be made on it.
    }

    /// <summary>Takes the loss of a watched display, in place of ending the process.</summary>
    /// <param name="display">The display.</param>
    /// <param name="data">The watched display's handle.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnExit(nint display, nint data)
    {
        var watched = GCHandle<Watched>.FromIntPtr(data).Target;
        watched.Link.Break();
        if (!watched.Link.WakesWaits)
        {
            return;
        }

        QueueRefusal(display, (nint)watched.Window, (nint)watched.InputMessage, (nint)watched.ConnectMessage, (nint)watched.NoReply);
    }

    /// <summary>What the handler of one display needs.</summary>
    /// <param name="Link">The connection.</param>
    /// <param name="Window">The window of the client.</param>
    /// <param name="InputMessage">The atom of the message an input method call waits for.</param>
    /// <param name="ConnectMessage">The atom of the message a call that connects waits for.</param>
    /// <param name="NoReply">An atom that names no property.</param>
    private sealed record Watched(X11Link Link, long Window, long InputMessage, long ConnectMessage, long NoReply);
}
