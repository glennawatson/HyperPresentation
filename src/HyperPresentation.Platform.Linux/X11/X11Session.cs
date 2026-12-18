// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Everything of a window that lives on one connection to an X server: the server's window, the atoms, the input method and the
/// watch. A window whose connection is lost gets a new session and lets this one go.
/// </summary>
[DebuggerDisplay("X11Session: window {Ids.Window}")]
internal sealed class X11Session : IDisposable
{
    /// <summary>The events a window asks for.</summary>
    private const nint WindowEvents = 1 | (1 << 1) | (1 << 2) | (1 << 3) | (1 << 5) | (1 << 6) | (1 << 15) | (1 << 17) | (1 << 21) | (1 << 22);

    /// <summary>The event mask for changes of properties.</summary>
    private const nint PropertyChangeMask = 1 << 22;

    /// <summary>The mask that tells of the root window changing size, as when displays are added or rearranged.</summary>
    private const nint StructureNotifyMask = 1 << 17;

    /// <summary>The longest atom name asked for, with its terminator.</summary>
    private const int AtomNameBuffer = 64;

    /// <summary>The first width of a window, at scale one.</summary>
    private const int InitialWidth = 1024;

    /// <summary>The first height of a window, at scale one.</summary>
    private const int InitialHeight = 768;

    /// <summary>The number of cursor shapes a window makes.</summary>
    private const int CursorCount = 8;

    /// <summary>The connection.</summary>
    private readonly X11DisplayHandle _connection;

    /// <summary>The atoms of the window's states.</summary>
    private readonly X11StateAtoms _stateAtoms;

    /// <summary>The settings database Xlib answers from for this display, built from text its parser can take.</summary>
    private readonly nint _database;

    /// <summary>Set once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="X11Session"/> class, which owns the display from here.</summary>
    /// <param name="opened">The open display.</param>
    /// <param name="displayName">The name it was opened by, or <see langword="null"/>.</param>
    /// <param name="wanted">The size to make the window, or an empty size for the first size at the display's scale.</param>
    /// <param name="logger">Receives errors.</param>
    /// <param name="patience">How long the server and the input method may take.</param>
    /// <param name="applicationId">The app's id, which names the window's class.</param>
    /// <exception cref="PlatformNotSupportedException">The server did not take the watch's connections.</exception>
    internal X11Session(nint opened, string? displayName, SurfaceSize wanted, ILogger logger, X11Patience patience, string applicationId)
    {
        _connection = new(opened);
        X11ErrorHandler.Register(opened, logger);

        var screen = NativeMethods.XDefaultScreen(Display);
        Depth = (uint)NativeMethods.XDefaultDepth(Display, screen);
        Root = NativeMethods.XRootWindow(Display, screen);

        // Before anything can ask Xlib for a setting: its parser crashes on some resource text any program can set.
        var resources = X11Resources.TextOf(Display);
        _database = X11Resources.Install(Display, resources);
        Scale = DisplayScale.FromDpi(X11Resources.ReadDpi(resources));

        // The first size is the same on screen at any scale, so it grows in pixels with the scale.
        Size = wanted.IsEmpty ? new((int)Math.Round(InitialWidth * Scale), (int)Math.Round(InitialHeight * Scale)) : wanted;
        var window = NativeMethods.XCreateSimpleWindow(Display, Root, 0, 0, (uint)Size.Width, (uint)Size.Height, 0, 0, 0);
        try
        {
            // The watch starts first, so that every request after it is one a silent server cannot hold the thread with.
            Watch = new(Display, displayName, window, patience.Interval, patience.Intervals);
        }
        catch (PlatformNotSupportedException)
        {
            X11Resources.Remove(Display, _database);
            _connection.LetGo();
            throw;
        }

        Watch.Start();
        Ids = new(window, NativeMethods.XCreateGC(Display, window, 0, 0), NativeMethods.XDefaultVisual(Display, screen), Intern("WM_DELETE_WINDOW"u8));
        Clipboard = new(Display, window, new(Intern("CLIPBOARD"u8), Intern("TARGETS"u8), Intern("UTF8_STRING"u8), Intern("HYPERPRESENTATION_PASTE"u8)));
        DropAtoms = new(
            Intern("XdndAware"u8),
            Intern("XdndEnter"u8),
            Intern("XdndPosition"u8),
            Intern("XdndStatus"u8),
            Intern("XdndLeave"u8),
            Intern("XdndDrop"u8),
            Intern("XdndFinished"u8),
            Intern("XdndTypeList"u8),
            Intern("XdndSelection"u8),
            Intern("XdndActionCopy"u8),
            Intern("text/uri-list"u8),
            Intern("HYPERPRESENTATION_DROP"u8));
        X11Drops.Declare(Display, window, DropAtoms);

        // Window managers read the class when the window is first mapped.
        X11WindowClass.Apply(Display, window, applicationId);
        X11WindowIcon.Apply(Display, window, AppIconResources.Read(Assembly.GetEntryAssembly(), AppIconResources.WindowIcon));
        Span<nint> protocols = [(nint)Ids.CloseAtom];
        _ = NativeMethods.XSetWMProtocols(Display, window, protocols, 1);
        _ = NativeMethods.XSelectInput(Display, window, WindowEvents);
        Drag = new(Display, window, Root, DropAtoms);
        Pointer = X11PressCalls.Of(Display, window, Drag);
        InputMethod = new(Display, window, Watch.Link);
        ResourcesAtom = Intern("RESOURCE_MANAGER"u8);

        // The desktop rewrites its resource text on the root window when the user changes the display scale.
        _ = NativeMethods.XSelectInput(Display, Root, PropertyChangeMask | StructureNotifyMask);

        // Each of these is a round trip to the server, so they are asked for once here and not on every maximise or full screen change.
        _stateAtoms = new(
            Intern("_NET_WM_STATE"u8),
            Intern("_NET_WM_STATE_MAXIMIZED_HORZ"u8),
            Intern("_NET_WM_STATE_MAXIMIZED_VERT"u8),
            Intern("_NET_WM_STATE_FULLSCREEN"u8),
            Intern("_NET_ACTIVE_WINDOW"u8),
            Intern("_NET_WM_STATE_HIDDEN"u8));
    }

    /// <summary>Gets the display.</summary>
    internal nint Display => _connection.Value;

    /// <summary>Gets the server's window and what draws to it.</summary>
    internal X11Ids Ids { get; }

    /// <summary>Gets the depth of the screen.</summary>
    internal uint Depth { get; }

    /// <summary>Gets the display's scale when the session opened.</summary>
    internal double Scale { get; }

    /// <summary>Gets the size the window was made.</summary>
    internal SurfaceSize Size { get; }

    /// <summary>Gets the root window.</summary>
    internal nint Root { get; }

    /// <summary>Gets the atom of the resource text.</summary>
    internal nint ResourcesAtom { get; }

    /// <summary>Gets the atoms of a drop.</summary>
    internal X11DropAtoms DropAtoms { get; }

    /// <summary>Gets the atoms of the window's states.</summary>
    internal ref readonly X11StateAtoms StateAtoms => ref _stateAtoms;

    /// <summary>Gets what a press needs of this connection.</summary>
    internal X11PressCalls Pointer { get; }

    /// <summary>Gets the drag the window starts.</summary>
    internal X11OutgoingDrag Drag { get; }

    /// <summary>Gets the clipboard.</summary>
    internal X11Clipboard Clipboard { get; }

    /// <summary>Gets the input method.</summary>
    internal X11InputMethod InputMethod { get; }

    /// <summary>Gets the watch on the server and the input method.</summary>
    internal X11Watch Watch { get; }

    /// <summary>Gets the cursors made so far. They are freed with the connection.</summary>
    internal nint[] Cursors { get; } = new nint[CursorCount];

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // A method that stopped answering, or whose connection is lost, is left behind here.
        InputMethod.Dispose();
        Close();
        Watch.Dispose();
    }

    /// <summary>Destroys the window and closes the connection, as far as Xlib and the input method allow.</summary>
    private void Close()
    {
        var link = Watch.Link;
        if (!link.CanClose)
        {
            // Xlib locked the display to the thread that found it broken, so any call here would wait for good.
            _connection.Abandon();
            return;
        }

        X11Resources.Remove(Display, _database);

        // A refusal to a waiting input method call is sent to the window, so it stays until the close that destroys it anyway.
        if (!link.IsLost)
        {
            _ = NativeMethods.XFreeGC(Display, (nint)Ids.Gc);
            if (!link.IsInputAbandoned)
            {
                _ = NativeMethods.XDestroyWindow(Display, (nint)Ids.Window);
            }
        }

        // Closing asks the server for an answer, which the watch still bounds. Closing a lost connection frees it without asking.
        link.EnterInput();
        _connection.LetGo();
        link.LeaveInput();
        Watch.Release();
    }

    /// <summary>Finds or makes an atom.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The atom.</returns>
    private nint Intern(ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[AtomNameBuffer];
        terminated.Clear();
        name.CopyTo(terminated);
        return NativeMethods.XInternAtom(Display, terminated, 0);
    }
}
