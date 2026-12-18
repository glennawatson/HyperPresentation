// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// One attempt to connect, on a thread of its own. Xlib has no time limit on connecting, and a server that accepts the socket and
/// then says nothing would otherwise hold the caller for good.
/// </summary>
/// <param name="connect">Connects, returning the connection or 0.</param>
/// <param name="abandon">Closes a connection that arrived after the caller gave up.</param>
internal sealed class X11Opening(Func<nint> connect, Action<nint> abandon)
{
    /// <summary>Guards the handing over of the connection.</summary>
    private readonly Lock _gate = new();

    /// <summary>The connection that arrived in time.</summary>
    private nint _display;

    /// <summary>Why connecting could not be tried at all.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Whether the caller has stopped waiting.</summary>
    private bool _taken;

    /// <summary>Connects and hands the connection over, or closes it when the caller has gone.</summary>
    internal void Run()
    {
        nint display = 0;
        ExceptionDispatchInfo? failure = null;
        try
        {
            display = connect();
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            // An exception left on this thread would end the process, so the caller's thread throws it.
            failure = ExceptionDispatchInfo.Capture(error);
        }

        lock (_gate)
        {
            if (!_taken)
            {
                _display = display;
                _failure = failure;
                return;
            }
        }

        if (display != 0)
        {
            abandon(display);
        }
    }

    /// <summary>Takes what has arrived and stops waiting for anything later.</summary>
    /// <returns>The connection, or 0 when there is none yet or the server refused.</returns>
    internal nint Take()
    {
        lock (_gate)
        {
            _taken = true;
            _failure?.Throw();
            return _display;
        }
    }
}
