// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Gives the program back its thread when the X server or the input method stops answering, which libX11 waits on for good.
/// A second connection asks the server a question over and over. A server that leaves it unanswered has stopped, and the window's
/// connection is shut down, which ends every wait on it. A server that answers while an input method call runs on shows that the
/// input method has stopped, and the call is told to give up, which leaves the window working without it.
/// </summary>
[DebuggerDisplay("X11Watch: {Link}")]
internal sealed class X11Watch : IDisposable
{
    /// <summary>The message the input method's replies come in.</summary>
    private const string InputMessage = "_XIM_PROTOCOL\0";

    /// <summary>The message the input method's answer to a new connection comes in.</summary>
    private const string ConnectMessage = "_XIM_XCONNECT\0";

    /// <summary>An atom no property is ever made with.</summary>
    private const string NoReplyName = "_HYPERPRESENTATION_NO_REPLY\0";

    /// <summary>More than the longest atom name asked for.</summary>
    private const int LongestName = 64;

    /// <summary>The bytes of an XEvent.</summary>
    private const int EventSize = 192;

    /// <summary>The bits of a resource id a client numbers itself, as the smallest any X server gives a client.</summary>
    private const int ClientIdBits = 18;

    /// <summary>Stops the asking thread.</summary>
    private readonly ManualResetEventSlim _stop = new();

    /// <summary>The second connection, which only the asking thread uses once it runs.</summary>
    private readonly X11DisplayHandle _asking;

    /// <summary>What is known of the second connection.</summary>
    private readonly X11Link _askingLink = new(false);

    /// <summary>The window's socket.</summary>
    private readonly Socket _watched;

    /// <summary>The second connection's socket.</summary>
    private readonly Socket _askingSocket;

    /// <summary>The window.</summary>
    private readonly nint _window;

    /// <summary>The atoms of the refusals sent to a waiting input method call.</summary>
    private readonly nint _inputMessage;

    /// <summary>The atom of the refusal to a waiting connection.</summary>
    private readonly nint _connectMessage;

    /// <summary>The atom that names no property.</summary>
    private readonly nint _noReply;

    /// <summary>Counts the ticks the server's question has waited.</summary>
    private readonly X11Stall _server;

    /// <summary>Counts the ticks the window's thread has been busy without coming round.</summary>
    private readonly X11Stall _window_;

    /// <summary>What the error handlers of the window's display hold.</summary>
    private readonly nint _watchedData;

    /// <summary>What the error handlers of the asking display hold.</summary>
    private readonly nint _askingData;

    /// <summary>Counts the ticks an input method call has run.</summary>
    private readonly X11Stall _input;

    /// <summary>The thread that asks.</summary>
    private readonly Thread _thread;

    /// <summary>The time between questions.</summary>
    private readonly TimeSpan _interval;

    /// <summary>The clock.</summary>
    private Timer? _clock;

    /// <summary>Counts up as questions are asked and answered, so it is odd while one waits.</summary>
    private int _questions;

    /// <summary>Set while an input method call is overdue.</summary>
    private int _inputOverdue;

    /// <summary>Set once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="X11Watch"/> class, and starts watching.</summary>
    /// <param name="display">The window's display.</param>
    /// <param name="displayName">The name the display was opened by, or <see langword="null"/>.</param>
    /// <param name="window">The window.</param>
    /// <param name="interval">The time between questions.</param>
    /// <param name="ticksAllowed">The intervals a question or an input method call may take.</param>
    /// <exception cref="PlatformNotSupportedException">The server did not take a second connection.</exception>
    internal X11Watch(nint display, string? displayName, nint window, TimeSpan interval, int ticksAllowed)
    {
        _window = window;
        _interval = interval;
        _server = new(ticksAllowed);
        _input = new(ticksAllowed);
        _window_ = new(ticksAllowed);
        _asking = new(X11Display.Open(displayName));
        if (_asking.IsInvalid)
        {
            throw new PlatformNotSupportedException("The X server did not take a second connection.");
        }

        _inputMessage = Intern(InputMessage);
        _connectMessage = Intern(ConnectMessage);
        _noReply = Intern(NoReplyName);
        _watched = SocketOf(display);
        _askingSocket = SocketOf(_asking.Value);
        _watchedData = X11IOErrors.Watch(display, window, Link, _inputMessage, _connectMessage, _noReply);
        _askingData = X11IOErrors.Watch(_asking.Value, window, _askingLink, _inputMessage, _connectMessage, _noReply);
        _thread = new(Ask) { IsBackground = true, Name = "X11 watch" };
    }

    /// <summary>Gets what is known of the window's connection.</summary>
    internal X11Link Link { get; } = new(true);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _stop.Set();

        // A question still waiting after an interval ends only when its connection is shut down. An answered one leaves it to be closed.
        if (_thread.IsAlive && !_thread.Join(_interval))
        {
            Shut(_askingSocket);
            _thread.Join();
        }

        _clock?.Dispose();
        _stop.Dispose();
        _watched.Dispose();
        _askingSocket.Dispose();
        if (_askingLink.IsLost)
        {
            _asking.Abandon();
        }
        else
        {
            _asking.LetGo();
            X11IOErrors.Release(_askingData);
        }
    }

    /// <summary>Tells whether two resource ids were numbered by the same client.</summary>
    /// <param name="other">The id in question.</param>
    /// <param name="window">A window of the client.</param>
    /// <returns><see langword="true"/> when they were.</returns>
    internal static bool IsOwn(nint other, nint window) => (other ^ window) >> ClientIdBits == 0;

    /// <summary>Tells whether a shutdown failed only because there is nothing left to shut.</summary>
    /// <param name="error">The error.</param>
    /// <returns>Whether it has gone.</returns>
    internal static bool IsGone(Exception error) => error is SocketException or ObjectDisposedException;

    /// <summary>Shuts a socket down, which ends every wait on it.</summary>
    /// <param name="socket">The socket.</param>
    internal static void Shut(Socket socket)
    {
        try
        {
            socket.Shutdown(SocketShutdown.Both);
        }
        catch (Exception error) when (IsGone(error))
        {
            // The server closed it first.
        }
    }

    /// <summary>Releases what the error handlers of the window's display hold, once that display is closed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Release() => X11IOErrors.Release(_watchedData);

    /// <summary>Starts asking, and the clock that times what is asked.</summary>
    internal void Start()
    {
        _thread.Start();
        _clock = new(static state => ((X11Watch)state!).Tick(), this, _interval, _interval);
    }

    /// <summary>Looks at what is waiting once, and acts on what has waited too long.</summary>
    internal void Tick()
    {
        Volatile.Write(ref _inputOverdue, _input.Tick(Link.InputCalls) ? 1 : 0);

        // A silent server costs nothing while the window only waits, so the connection is kept until the thread is stuck on it.
        var silent = _server.Tick(Volatile.Read(ref _questions));
        var stuck = _window_.Tick(Link.WindowCalls);
        if (!silent || !stuck || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        Link.Lose();
        Shut(_watched);
        Shut(_askingSocket);
    }

    /// <summary>Gives a display's socket without taking it over.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The socket.</returns>
    private static Socket SocketOf(nint display) => new(new SafeSocketHandle(NativeMethods.XConnectionNumber(display), false));

    /// <summary>Finds an atom on the second connection.</summary>
    /// <param name="name">Its name, ending in a zero.</param>
    /// <returns>The atom.</returns>
    private nint Intern(string name)
    {
        Span<byte> bytes = stackalloc byte[LongestName];
        for (var at = 0; at < name.Length; at++)
        {
            bytes[at] = (byte)name[at];
        }

        return NativeMethods.XInternAtom(_asking.Value, bytes[..name.Length], 0);
    }

    /// <summary>Asks the server a question each interval, and tells an overdue input method call to give up.</summary>
    private void Ask()
    {
        while (!_stop.Wait(_interval) && !_askingLink.IsLost && !Link.IsLost)
        {
            // Refusing asks the server too, so it counts as part of the question: a server that stops during it is found silent.
            _ = Interlocked.Increment(ref _questions);
            if (Volatile.Read(ref _inputOverdue) != 0)
            {
                Refuse();
            }

            _ = NativeMethods.XSync(_asking.Value, 0);
            _ = Interlocked.Increment(ref _questions);
        }
    }

    /// <summary>Sends the window the answers that make a waiting input method call fail.</summary>
    private void Refuse()
    {
        Link.AbandonInput();
        Span<byte> xevent = stackalloc byte[EventSize];
        X11IOErrors.WriteRefusal(xevent, _window, _connectMessage, _noReply);
        _ = NativeMethods.XSendEvent(_asking.Value, _window, 0, 0, xevent);
        X11IOErrors.WriteRefusal(xevent, _window, _inputMessage, _noReply);
        _ = NativeMethods.XSendEvent(_asking.Value, _window, 0, 0, xevent);
        RefuseSelections(xevent);
    }

    /// <summary>
    /// Answers, with nothing, a call that waits for the input method before it has connected. Xlib asks the method for its settings
    /// through a window of its own, which it never names, so every other window this client has on the root is answered.
    /// </summary>
    /// <param name="xevent">Room for one event.</param>
    private void RefuseSelections(Span<byte> xevent)
    {
        var root = NativeMethods.XRootWindow(_asking.Value, NativeMethods.XDefaultScreen(_asking.Value));

        // A failed query leaves no children, and freeing none is allowed.
        _ = NativeMethods.XQueryTree(_asking.Value, root, out _, out _, out var children, out var count);

        for (var at = 0; at < (int)count; at++)
        {
            var child = Marshal.ReadIntPtr(children, at * nint.Size);
            if (child == _window || !IsOwn(child, _window))
            {
                continue;
            }

            X11IOErrors.WriteNoSelection(xevent, child);
            _ = NativeMethods.XSendEvent(_asking.Value, child, 0, 0, xevent);
        }

        _ = NativeMethods.XFree(children);
    }
}
