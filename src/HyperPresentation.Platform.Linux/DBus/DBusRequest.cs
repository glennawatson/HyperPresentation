// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>A call another program made to an object this connection serves, with the means to answer it once.</summary>
[DebuggerDisplay("DBusRequest: {Message.Interface}.{Message.Member}")]
internal sealed class DBusRequest
{
    /// <summary>The connection the call came in on.</summary>
    private readonly DBusConnection _connection;

    /// <summary>Initializes a new instance of the <see cref="DBusRequest"/> class.</summary>
    /// <param name="connection">The connection the call came in on.</param>
    /// <param name="message">The call.</param>
    internal DBusRequest(DBusConnection connection, DBusMessage message)
    {
        _connection = connection;
        Message = message;
    }

    /// <summary>Gets the call.</summary>
    internal DBusMessage Message { get; }

    /// <summary>Gets a value indicating whether the call has been answered.</summary>
    internal bool ReplySent { get; private set; }

    /// <summary>Gets a value indicating whether the call asks for a description of the object.</summary>
    internal bool IsIntrospection =>
        Message.Interface == DBusProtocol.IntrospectableInterface && Message.Member == DBusProtocol.IntrospectMethod;

    /// <summary>Starts the reply that says the call succeeded.</summary>
    /// <param name="signature">The signature of the results, or <see langword="null"/> when there are none.</param>
    /// <returns>The writer, ready for the results.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal DBusMessageWriter CreateReplyWriter(string? signature) => DBusMessageWriter.Reply(Message, signature);

    /// <summary>Sends a reply, unless the caller asked for none.</summary>
    /// <param name="reply">The reply.</param>
    internal void Reply(DBusOutgoingMessage reply)
    {
        ArgumentNullException.ThrowIfNull(reply);
        ReplySent = true;
        if (Message.NoReplyExpected)
        {
            reply.Dispose();
            return;
        }

        _ = _connection.TrySend(reply);
    }

    /// <summary>Answers that the call failed.</summary>
    /// <param name="errorName">The name of the error.</param>
    /// <param name="text">What went wrong, for people to read.</param>
    internal void ReplyError(string errorName, string text)
    {
        var writer = DBusMessageWriter.Error(Message, errorName, text);
        try
        {
            Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers that the object has no such method.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ReplyUnknownMethod() =>
        ReplyError(DBusProtocol.UnknownMethodError, $"There is no method {Message.Member} on the interface {Message.Interface}.");
}
