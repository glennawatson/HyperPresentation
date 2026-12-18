// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// An input method server that takes a client as far as connecting and then says nothing more, as one that has hung does. It runs on
/// a connection of its own to the test server, and is listed on the root window until disposed.
/// </summary>
[DebuggerDisplay("SilentInputMethodServer: connections {Connections}")]
internal sealed class SilentInputMethodServer : IDisposable
{
    /// <summary>The value of XMODIFIERS that picks this server.</summary>
    internal const string Modifiers = "@im=hyperpresentation-silent";

    /// <summary>The name the server owns.</summary>
    private const string ServerName = "@server=hyperpresentation-silent";

    /// <summary>The root property that lists the servers.</summary>
    private const string Servers = "XIM_SERVERS";

    /// <summary>The message a client connects with.</summary>
    private const string Connect = "_XIM_XCONNECT";

    /// <summary>The locales served.</summary>
    private const string Locales = "@locale=C,POSIX,en,en_US,en_GB,en_AU,en_NZ,en_CA,en_IE,en_IN,de,fr,es";

    /// <summary>The transport served.</summary>
    private const string Transport = "@transport=X/";

    /// <summary>The bytes of an XEvent.</summary>
    private const int EventSize = 192;

    /// <summary>The XEvent type of a selection request.</summary>
    private const int SelectionRequest = 30;

    /// <summary>The XEvent type of a selection notification.</summary>
    private const int SelectionNotify = 31;

    /// <summary>The XEvent type of a client message.</summary>
    private const int ClientMessage = 33;

    /// <summary>Where a selection request names who asks.</summary>
    private const int RequestorOffset = 40;

    /// <summary>Where a selection request names the selection.</summary>
    private const int SelectionOffset = 48;

    /// <summary>Where a selection request names the target.</summary>
    private const int TargetOffset = 56;

    /// <summary>Where a selection request names the property.</summary>
    private const int PropertyOffset = 64;

    /// <summary>Where a client message holds its first value.</summary>
    private const int ValueOffset = 56;

    /// <summary>Where a client message holds its type.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>Where a selection notification names who asked.</summary>
    private const int NotifyRequestorOffset = 32;

    /// <summary>Where a selection notification names the selection.</summary>
    private const int NotifySelectionOffset = 40;

    /// <summary>Where a selection notification names the target.</summary>
    private const int NotifyTargetOffset = 48;

    /// <summary>Where a selection notification names the property.</summary>
    private const int NotifyPropertyOffset = 56;

    /// <summary>The bits of a character.</summary>
    private const int Bytes = 8;

    /// <summary>The largest message the server takes in a client message.</summary>
    private const int DividingSize = 20;

    /// <summary>How long the thread rests when nothing waits.</summary>
    private const int RestMilliseconds = 5;

    /// <summary>The connection.</summary>
    private readonly X11Peer _peer;

    /// <summary>Set to end the thread.</summary>
    private readonly ManualResetEventSlim _stop = new();

    /// <summary>Answers clients.</summary>
    private readonly Thread _thread;

    /// <summary>Whether a client is told the locales and transport, so that it gets as far as connecting.</summary>
    private readonly bool _answers;

    /// <summary>Whether a client that connects is answered.</summary>
    private readonly bool _replies;

    /// <summary>The clients connected.</summary>
    private int _connections;

    /// <summary>The selection requests seen.</summary>
    private int _requests;

    /// <summary>Initializes a new instance of the <see cref="SilentInputMethodServer"/> class.</summary>
    /// <param name="display">The test server's display.</param>
    /// <param name="answersSelections">Whether it answers before it goes quiet; when not, a client never gets to connect.</param>
    internal SilentInputMethodServer(string display, bool answersSelections)
        : this(display, answersSelections, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SilentInputMethodServer"/> class that may leave a connecting client waiting.</summary>
    /// <param name="display">The display to advertise on.</param>
    /// <param name="answersSelections">Whether it answers for its locales and transports.</param>
    /// <param name="repliesToConnect">Whether it answers a client that connects.</param>
    internal SilentInputMethodServer(string display, bool answersSelections, bool repliesToConnect)
    {
        _replies = repliesToConnect;
        _answers = answersSelections;
        _peer = new(display);
        _peer.SetRootNumbers(Servers, [_peer.Atom(ServerName)]);
        _peer.OwnSelection(ServerName);

        // A client looks these atoms up without making them, so a server must have made them.
        _ = _peer.Atom("LOCALES");
        _ = _peer.Atom("TRANSPORT");
        _thread = new(Serve) { IsBackground = true, Name = "Silent input method" };
        _thread.Start();
    }

    /// <summary>Gets the number of clients that have connected.</summary>
    internal int Connections => Volatile.Read(ref _connections);

    /// <summary>Gets the number of selection requests seen.</summary>
    internal int Requests => Volatile.Read(ref _requests);

    /// <inheritdoc/>
    public void Dispose()
    {
        _stop.Set();
        _thread.Join();
        _peer.RemoveRootProperty(Servers);
        _peer.Dispose();
        _stop.Dispose();
    }

    /// <summary>Answers until disposed.</summary>
    private void Serve()
    {
        Span<byte> xevent = stackalloc byte[EventSize];
        while (!_stop.Wait(RestMilliseconds))
        {
            while (LinuxNative.XPending(_peer.Display) > 0)
            {
                _ = LinuxNative.XNextEvent(_peer.Display, xevent);
                var type = MemoryMarshal.Read<int>(xevent);
                if (type == SelectionRequest)
                {
                    _ = Interlocked.Increment(ref _requests);
                    Answer(xevent);
                }
                else if (type == ClientMessage && MemoryMarshal.Read<nint>(xevent[MessageTypeOffset..]) == _peer.Atom(Connect))
                {
                    if (_replies)
                    {
                        _peer.SendMessage(MemoryMarshal.Read<nint>(xevent[ValueOffset..]), new(Connect, _peer.Window, 0, 0, DividingSize, 0));
                    }

                    _ = Interlocked.Increment(ref _connections);
                }
            }
        }
    }

    /// <summary>Answers a request for the locales or the transport.</summary>
    /// <param name="request">The selection request.</param>
    private void Answer(ReadOnlySpan<byte> request)
    {
        if (!_answers)
        {
            return;
        }

        var requestor = MemoryMarshal.Read<nint>(request[RequestorOffset..]);
        var target = MemoryMarshal.Read<nint>(request[TargetOffset..]);
        var property = MemoryMarshal.Read<nint>(request[PropertyOffset..]);
        var text = Encoding.ASCII.GetBytes(target == _peer.Atom("LOCALES") ? Locales : Transport);
        _ = LinuxNative.XChangeProperty(_peer.Display, requestor, property, target, Bytes, 0, text, text.Length);
        Span<byte> notify = stackalloc byte[EventSize];
        notify.Clear();
        MemoryMarshal.Write(notify, SelectionNotify);
        MemoryMarshal.Write(notify[NotifyRequestorOffset..], requestor);
        MemoryMarshal.Write(notify[NotifySelectionOffset..], MemoryMarshal.Read<nint>(request[SelectionOffset..]));
        MemoryMarshal.Write(notify[NotifyTargetOffset..], target);
        MemoryMarshal.Write(notify[NotifyPropertyOffset..], property);
        _ = LinuxNative.XSendEvent(_peer.Display, requestor, 0, 0, notify);
        _ = LinuxNative.XFlush(_peer.Display);
    }
}
