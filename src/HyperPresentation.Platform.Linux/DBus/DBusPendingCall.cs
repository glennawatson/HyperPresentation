// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>A call sent and waiting for its reply. Cancelling the wait forgets the call, so a late reply is dropped and nothing is left unread.</summary>
[DebuggerDisplay("DBusPendingCall: {_serial}")]
internal sealed class DBusPendingCall
{
    /// <summary>The connection the call went out on.</summary>
    private readonly DBusConnection _connection;

    /// <summary>The call's serial, which its reply names.</summary>
    private readonly uint _serial;

    /// <summary>The reply, once it comes.</summary>
    private readonly TaskCompletionSource<DBusMessage> _reply = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The token that stops the wait.</summary>
    private CancellationToken _cancellationToken;

    /// <summary>The registration that forgets the call when the wait stops.</summary>
    private CancellationTokenRegistration _registration;

    /// <summary>Initializes a new instance of the <see cref="DBusPendingCall"/> class.</summary>
    /// <param name="connection">The connection the call goes out on.</param>
    /// <param name="serial">The call's serial.</param>
    internal DBusPendingCall(DBusConnection connection, uint serial)
    {
        _connection = connection;
        _serial = serial;
    }

    /// <summary>Gets the task that completes with the reply.</summary>
    internal Task<DBusMessage> Reply => _reply.Task;

    /// <summary>Cancels the call a token registration carries.</summary>
    /// <param name="state">The registration's state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CancelRegistered(object? state) => (state as DBusPendingCall)?.Cancel();

    /// <summary>Stops waiting when a token is cancelled.</summary>
    /// <param name="cancellationToken">The token.</param>
    internal void StopWhen(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        _registration = cancellationToken.UnsafeRegister(CancelRegistered, this);
    }

    /// <summary>Completes the call with its reply: the message on success, an exception for an error reply.</summary>
    /// <param name="reply">The reply, which the waiter now owns, or which is dropped when nobody waits.</param>
    internal void Complete(DBusMessage reply)
    {
        _ = _registration.Unregister();
        if (reply.Type == DBusMessageType.Error)
        {
            var error = DBusErrorException.From(reply);
            reply.Dispose();
            _ = _reply.TrySetException(error);
            return;
        }

        if (!_reply.TrySetResult(reply))
        {
            reply.Dispose();
        }
    }

    /// <summary>Fails the call because the connection closed.</summary>
    /// <param name="reason">Why it closed.</param>
    internal void Fail(IOException reason)
    {
        _ = _registration.Unregister();
        _ = _reply.TrySetException(reason);
    }

    /// <summary>Forgets the call and ends the wait as cancelled.</summary>
    private void Cancel()
    {
        _connection.Forget(_serial);
        _ = _reply.TrySetCanceled(_cancellationToken);
    }
}
