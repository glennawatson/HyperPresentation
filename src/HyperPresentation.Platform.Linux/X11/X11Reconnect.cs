// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Looks for a server to connect to again, on a thread of its own so the window's thread keeps running. It tries a few times, as a
/// server that is restarting refuses for a while.
/// </summary>
[DebuggerDisplay("X11Reconnect: finished {IsFinished}")]
internal sealed class X11Reconnect : IDisposable
{
    /// <summary>Guards the result.</summary>
    private readonly Lock _gate = new();

    /// <summary>Ends the pause between attempts.</summary>
    private readonly ManualResetEventSlim _stop = new();

    /// <summary>Opens a connection, giving 0 when there is none.</summary>
    private readonly Func<nint> _open;

    /// <summary>Closes a connection nobody wants.</summary>
    private readonly Action<nint> _close;

    /// <summary>Called when the search ends.</summary>
    private readonly Action _finished;

    /// <summary>The time between attempts.</summary>
    private readonly TimeSpan _pause;

    /// <summary>The attempts made at most.</summary>
    private readonly int _attempts;

    /// <summary>The connection found and not taken.</summary>
    private nint _display;

    /// <summary>Set once the result is in.</summary>
    private bool _done;

    /// <summary>Set once nobody waits for the result.</summary>
    private bool _abandoned;

    /// <summary>Initializes a new instance of the <see cref="X11Reconnect"/> class, and starts looking.</summary>
    /// <param name="open">Opens a connection, giving 0 when there is none.</param>
    /// <param name="close">Closes a connection nobody wants.</param>
    /// <param name="finished">Called when the search ends.</param>
    /// <param name="pause">The time between attempts.</param>
    /// <param name="attempts">The attempts made at most.</param>
    internal X11Reconnect(Func<nint> open, Action<nint> close, Action finished, TimeSpan pause, int attempts)
    {
        _open = open;
        _close = close;
        _finished = finished;
        _pause = pause;
        _attempts = attempts;
        new Thread(Search) { IsBackground = true, Name = "X11 reconnect" }.Start();
    }

    /// <summary>Gets a value indicating whether the search has ended.</summary>
    internal bool IsFinished
    {
        get
        {
            lock (_gate)
            {
                return _done;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_abandoned)
            {
                return;
            }

            _abandoned = true;
            _stop.Set();

            // A search still running disposes the pause itself, as it may be about to wait on it.
            if (_done)
            {
                _stop.Dispose();
            }
        }

        Discard(Take());
    }

    /// <summary>Takes the connection found.</summary>
    /// <returns>The connection, which the caller now owns, or 0 when there is none.</returns>
    internal nint Take()
    {
        lock (_gate)
        {
            var found = _display;
            _display = 0;
            return found;
        }
    }

    /// <summary>Closes a connection, if there is one.</summary>
    /// <param name="display">The connection, or 0.</param>
    private void Discard(nint display)
    {
        if (display != 0)
        {
            _close(display);
        }
    }

    /// <summary>Tries until a connection opens, the attempts run out or nobody waits.</summary>
    private void Search()
    {
        nint found = 0;
        for (var attempt = 0; attempt < _attempts && !_stop.Wait(attempt == 0 ? TimeSpan.Zero : _pause); attempt++)
        {
            found = _open();
            if (found != 0)
            {
                break;
            }
        }

        lock (_gate)
        {
            _done = true;
            if (!_abandoned)
            {
                _display = found;

                // Told under the lock, so that a disposed window is never woken.
                _finished();
                return;
            }

            _stop.Dispose();
        }

        Discard(found);
    }
}
