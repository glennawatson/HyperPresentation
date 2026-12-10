// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>An X11 window on the shared test X server, with a second connection that plays the other programs, and a record of what the window reported.</summary>
[DebuggerDisplay("X11WindowHarness: {Name}")]
internal sealed class X11WindowHarness : IDisposable
{
    /// <summary>The longest a test waits for the window to react, in seconds.</summary>
    private const double TimeoutSeconds = 20;

    /// <summary>The longest one pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 10;

    /// <summary>The longest the test waits for the server to start, in seconds.</summary>
    private const double StartSeconds = 30;

    /// <summary>The X event type of the pointer leaving the window.</summary>
    private const int LeaveNotifyType = 8;

    /// <summary>What the window reported to followers.</summary>
    private readonly List<WindowEvent> _events = [];

    /// <summary>The file lists the window published.</summary>
    private readonly List<string[]> _drops = [];

    /// <summary>What the peer received while the window was pumped.</summary>
    private readonly List<PeerEvent> _peerEvents = [];

    /// <summary>The window events subscription.</summary>
    private readonly IDisposable _following;

    /// <summary>The file drops subscription.</summary>
    private readonly IDisposable _followingDrops;

    /// <summary>Initializes a new instance of the <see cref="X11WindowHarness"/> class.</summary>
    /// <param name="name">The display name.</param>
    private X11WindowHarness(string name)
    {
        Name = name;
        Window = new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, name);
        Peer = new(name);
        _following = Window.Events.SubscribeSafe(_events.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
        _followingDrops = Window.FileDrops.SubscribeSafe(_drops.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
    }

    /// <summary>Gets the display name.</summary>
    internal string Name { get; }

    /// <summary>Gets the window under test.</summary>
    internal X11Window Window { get; }

    /// <summary>Gets the connection that plays the other programs.</summary>
    internal X11Peer Peer { get; }

    /// <summary>Gets what the window reported to followers.</summary>
    internal IReadOnlyList<WindowEvent> Events => _events;

    /// <summary>Gets the file lists the window published.</summary>
    internal IReadOnlyList<string[]> Drops => _drops;

    /// <summary>Gets what the peer received while the window was pumped.</summary>
    internal IReadOnlyList<PeerEvent> PeerEvents => _peerEvents;

    /// <inheritdoc/>
    public void Dispose()
    {
        _following.Dispose();
        _followingDrops.Dispose();
        Peer.Dispose();
        Window.Dispose();
    }

    /// <summary>Opens a window on the shared X server, or skips the test when no X server can run.</summary>
    /// <returns>The harness.</returns>
    internal static async Task<X11WindowHarness> StartAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(StartSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token).ConfigureAwait(false) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return null!;
        }

        return new(name);
    }

    /// <summary>Pumps the window, and takes what the peer receives, until a condition holds or the time runs out.</summary>
    /// <param name="done">The condition.</param>
    /// <returns><see langword="true"/> when the condition held.</returns>
    internal bool PumpUntil(Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started).TotalSeconds > TimeoutSeconds)
            {
                return false;
            }

            Pump();
        }

        return true;
    }

    /// <summary>
    /// Sends the window a pointer leave and pumps until the window reports it. The server delivers events in the order they were sent,
    /// so everything sent before the call has been handled when it returns.
    /// </summary>
    /// <returns><see langword="true"/> when the leave was reported.</returns>
    internal bool Flush()
    {
        var before = _events.Count(static found => found.Kind == WindowEventKind.PointerLeft);
        Peer.SendPlain((nint)Window.NativeHandle, LeaveNotifyType);
        return PumpUntil(() => _events.Count(static found => found.Kind == WindowEventKind.PointerLeft) > before);
    }

    /// <summary>
    /// Makes sure the server has taken the window's requests, such as its choice of events on the root window, and forgets what was reported.
    /// A change made on another connection before that would go unseen by the window.
    /// </summary>
    /// <returns><see langword="true"/> when the server answered.</returns>
    internal bool Settle()
    {
        var settled = Flush();
        _events.Clear();
        return settled;
    }

    /// <summary>Pumps only the window until a condition holds or the time runs out, for when another thread is using the peer.</summary>
    /// <param name="done">The condition.</param>
    /// <returns><see langword="true"/> when the condition held.</returns>
    internal bool PumpWindowUntil(Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started).TotalSeconds > TimeoutSeconds)
            {
                return false;
            }

            Window.PumpEvents(PumpMilliseconds);
        }

        return true;
    }

    /// <summary>Pumps the window once and takes what the peer receives.</summary>
    internal void Pump()
    {
        Window.PumpEvents(PumpMilliseconds);
        _peerEvents.AddRange(Peer.Drain());
    }

    /// <summary>Pumps the window until it has reported a number of events, and the peer's own events have settled.</summary>
    /// <param name="count">The number of events.</param>
    /// <returns><see langword="true"/> when the window reported them.</returns>
    internal bool PumpUntilEvents(int count) => PumpUntil(() => _events.Count >= count);
}
