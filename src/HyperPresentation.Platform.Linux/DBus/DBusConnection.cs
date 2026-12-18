// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// A connection to a message bus that speaks D-Bus. It connects and signs in, takes the unique name the bus gives it, then runs one loop that reads every
/// message and one that sends them in order. Replies go to the calls waiting for them, calls go to the handler of their object path,
/// and signals go to the subscriptions whose rule they fit. Every failure of the socket closes the connection, which fails the calls
/// still waiting and ends the subscriptions, with an <see cref="IOException"/>.
/// </summary>
[DebuggerDisplay("DBusConnection: {UniqueName}")]
public sealed class DBusConnection : IDisposable
{
    /// <summary>The bus method that gives a new connection its unique name.</summary>
    private const string HelloMethod = "Hello";

    /// <summary>The bus method that starts sending the signals a rule matches.</summary>
    private const string AddMatchMethod = "AddMatch";

    /// <summary>The bus method that stops sending them.</summary>
    private const string RemoveMatchMethod = "RemoveMatch";

    /// <summary>The bus address.</summary>
    private readonly string _address;

    /// <summary>Guards the calls waiting, the handler and subscription lists, the socket and the closed state.</summary>
    private readonly Lock _gate = new();

    /// <summary>The calls waiting for their replies, by serial.</summary>
    private readonly Dictionary<uint, DBusPendingCall> _pending = [];

    /// <summary>
    /// The messages waiting to be sent. The loop that sends reads it, and so does Close, which returns the buffers of the messages
    /// left unsent, so it has more than one reader.
    /// </summary>
    private readonly Channel<DBusOutgoingMessage> _outgoing = Channel.CreateUnbounded<DBusOutgoingMessage>();

    /// <summary>The handlers of calls; replaced whole on a change, so a call reads it without the lock.</summary>
    private DBusMethodHandler[] _handlers = [];

    /// <summary>The subscriptions to signals; replaced whole on a change.</summary>
    private DBusSignalSubscription[] _subscriptions = [];

    /// <summary>The socket, once connected.</summary>
    private DBusSocket? _socket;

    /// <summary>Why the connection closed, once it has.</summary>
    private IOException? _closed;

    /// <summary>The last serial given to a message.</summary>
    private int _serial;

    /// <summary>Initializes a new instance of the <see cref="DBusConnection"/> class.</summary>
    /// <param name="address">The bus address, such as <c>unix:path=/run/user/1000/bus</c>.</param>
    public DBusConnection(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        _address = address;
    }

    /// <summary>Gets the unique name the bus gave the connection, once connected.</summary>
    public string? UniqueName { get; private set; }

    /// <summary>Closes the connection.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Close(new("The connection to the bus was closed."));

    /// <summary>Connects, signs in and asks the bus for the connection's unique name.</summary>
    /// <param name="cancellationToken">Stops connecting.</param>
    /// <returns>A task that completes once the connection has its unique name.</returns>
    /// <exception cref="IOException">The bus cannot be reached, refuses the sign-in or closes the connection.</exception>
    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        var socket = await DBusSocket.ConnectAsync(_address, cancellationToken).ConfigureAwait(false);
        try
        {
            await socket.SignInAsync(cancellationToken).ConfigureAwait(false);
            Attach(socket);
        }
        catch (Exception ex) when (ex is not (IOException or OperationCanceledException))
        {
            socket.Dispose();
            throw new IOException("Could not sign in to the bus.", ex);
        }
        catch
        {
            socket.Dispose();
            throw;
        }

        Run(socket);
        UniqueName = await CallAsync(BusCall(HelloMethod, null), static reply => reply.GetBodyReader().ReadString(), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Calls a method and waits for its reply.</summary>
    /// <param name="call">The call, which is sent and then returned to the pool.</param>
    /// <param name="cancellationToken">Stops waiting; the call is then forgotten and a late reply dropped.</param>
    /// <returns>The reply, which the caller disposes.</returns>
    /// <exception cref="DBusErrorException">The call was answered with an error.</exception>
    /// <exception cref="IOException">The connection closed before the reply came.</exception>
    public Task<DBusMessage> CallAsync(DBusOutgoingMessage call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        var serial = NextSerial();
        call.SetSerial(serial);
        var pending = new DBusPendingCall(this, serial);
        lock (_gate)
        {
            if (_closed is not null)
            {
                call.Dispose();
                return Task.FromException<DBusMessage>(Closed());
            }

            _pending.Add(serial, pending);
        }

        pending.StopWhen(cancellationToken);

        // A call the closed connection drops is failed by Close, so the result of queueing it is not needed here.
        _ = Enqueue(call);
        return pending.Reply;
    }

    /// <summary>Calls a method and reads its reply.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="read">Reads the result from the reply, which is disposed after.</param>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>The result.</returns>
    public async Task<T> CallAsync<T>(DBusOutgoingMessage call, Func<DBusMessage, T> read, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        using var reply = await CallAsync(call, cancellationToken).ConfigureAwait(false);
        return read(reply);
    }

    /// <summary>Sends a message that needs no reply, such as a signal or the reply to a call.</summary>
    /// <param name="message">The message, which is sent and then returned to the pool.</param>
    /// <returns><see langword="false"/> when the connection is closed and the message was dropped.</returns>
    public bool TrySend(DBusOutgoingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        message.SetSerial(NextSerial());
        return Enqueue(message);
    }

    /// <summary>Answers the calls to an object path, and optionally to the paths under it, with a handler.</summary>
    /// <param name="path">The object path.</param>
    /// <param name="childPaths">Whether calls to the paths under it come to the handler too.</param>
    /// <param name="handle">Answers one call before it returns.</param>
    public void AddMethodHandler(string path, bool childPaths, Action<DBusRequest> handle)
    {
        var handler = new DBusMethodHandler(path, childPaths, handle);
        lock (_gate)
        {
            _handlers = [.. _handlers, handler];
        }
    }

    /// <summary>Asks the bus for the signals that fit a rule and hands them to a receiver.</summary>
    /// <param name="rule">The signals wanted.</param>
    /// <param name="received">Reads one signal before it returns.</param>
    /// <param name="ended">Told once why no more signals will come: the connection closed, or the receiver threw.</param>
    /// <param name="cancellationToken">Stops asking.</param>
    /// <returns>The subscription, which stops the signals when disposed.</returns>
    /// <exception cref="IOException">The connection is closed.</exception>
    public async Task<DBusSignalSubscription> SubscribeAsync(DBusMatchRule rule, Action<DBusMessage> received, Action<Exception> ended, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var subscription = new DBusSignalSubscription(this, rule, received, ended);
        lock (_gate)
        {
            if (_closed is not null)
            {
                throw Closed();
            }

            _subscriptions = [.. _subscriptions, subscription];
        }

        try
        {
            using var reply = await CallAsync(BusCall(AddMatchMethod, rule.Text()), cancellationToken).ConfigureAwait(false);
            return subscription;
        }
        catch
        {
            Remove(subscription);
            throw;
        }
    }

    /// <summary>Forgets a call nobody waits for any more.</summary>
    /// <param name="serial">The call's serial.</param>
    public void Forget(uint serial)
    {
        lock (_gate)
        {
            _ = _pending.Remove(serial);
        }
    }

    /// <summary>Drops a subscription and asks the bus to stop sending its signals.</summary>
    /// <param name="subscription">The subscription.</param>
    /// <exception cref="ArgumentNullException"><paramref name="subscription"/> is <see langword="null"/>.</exception>
    public void Unsubscribe(DBusSignalSubscription subscription)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        Remove(subscription);
        _ = TrySend(BusCall(RemoveMatchMethod, subscription.Rule.Text()));
    }

    /// <summary>Writes a call of a method of the bus itself, with one string argument or none.</summary>
    /// <param name="member">The method.</param>
    /// <param name="argument">The argument, or <see langword="null"/> for none.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage BusCall(string member, string? argument)
    {
        var signature = argument is null ? null : DBusProtocol.StringSignature;
        var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, DBusProtocol.BusInterface, member, signature);
        try
        {
            if (argument is not null)
            {
                writer.WriteString(argument);
            }

            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Keeps the connected socket, unless the connection was closed while it connected.</summary>
    /// <param name="socket">The socket.</param>
    private void Attach(DBusSocket socket)
    {
        lock (_gate)
        {
            if (_closed is not null)
            {
                throw Closed();
            }

            _socket = socket;
        }
    }

    /// <summary>
    /// Starts the loops that read and send. Nothing awaits them: each turns every failure into the reason the connection closes, and
    /// the read loop disposes the socket once it stops.
    /// </summary>
    /// <param name="socket">The signed-in socket.</param>
    private void Run(DBusSocket socket)
    {
        _ = ReadAsync(socket);
        _ = WriteAsync(socket);
    }

    /// <summary>Reads every message until the connection closes, then closes it for the reason the reading stopped.</summary>
    /// <param name="socket">The socket.</param>
    /// <returns>A task that completes once reading stops.</returns>
    private async Task ReadAsync(DBusSocket socket)
    {
        IOException reason;
        try
        {
            while (await socket.ReceiveAsync(CancellationToken.None).ConfigureAwait(false) is { } message)
            {
                Dispatch(message);
            }

            reason = new("The bus closed the connection.");
        }
        catch (Exception ex)
        {
            // Nothing awaits this loop, so every failure is turned into the reason the connection closed: a socket error, the socket
            // closed by Close, or a message the bus should never have passed on.
            reason = ex as IOException ?? new IOException("Reading from the bus failed.", ex);
        }

        Close(reason);
        socket.Dispose();
    }

    /// <summary>Sends the messages in order until the connection closes.</summary>
    /// <param name="socket">The socket.</param>
    /// <returns>A task that completes once sending stops.</returns>
    private async Task WriteAsync(DBusSocket socket)
    {
        var outgoing = _outgoing.Reader;
        try
        {
            // A message already queued is read without waiting.
            while (await outgoing.WaitToReadAsync(CancellationToken.None).ConfigureAwait(false))
            {
                var message = await outgoing.ReadAsync(CancellationToken.None).ConfigureAwait(false);
                try
                {
                    await socket.SendAsync(message.Bytes, CancellationToken.None).ConfigureAwait(false);
                }
                finally
                {
                    message.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            // Nothing awaits this loop either; a failed send closes the connection.
            Close(new("Sending to the bus failed.", ex));
        }
    }

    /// <summary>Hands a received message to whoever takes it.</summary>
    /// <param name="message">The message.</param>
    private void Dispatch(DBusMessage message)
    {
        switch (message.Type)
        {
            case DBusMessageType.MethodReturn or DBusMessageType.Error:
            {
                Answer(message);
                break;
            }

            case DBusMessageType.Signal:
            {
                Notify(message);
                break;
            }

            case DBusMessageType.MethodCall:
            {
                Serve(message);
                break;
            }

            default:
            {
                message.Dispose();
                break;
            }
        }
    }

    /// <summary>Completes the call a reply answers, or drops a reply nobody waits for.</summary>
    /// <param name="reply">The reply.</param>
    private void Answer(DBusMessage reply)
    {
        DBusPendingCall? call;
        lock (_gate)
        {
            _ = _pending.Remove(reply.ReplySerial, out call);
        }

        if (call is null)
        {
            reply.Dispose();
            return;
        }

        call.Complete(reply);
    }

    /// <summary>Hands a signal to every subscription it fits.</summary>
    /// <param name="signal">The signal.</param>
    private void Notify(DBusMessage signal)
    {
        try
        {
            foreach (var subscription in Volatile.Read(ref _subscriptions))
            {
                subscription.Deliver(signal);
            }
        }
        finally
        {
            signal.Dispose();
        }
    }

    /// <summary>Hands a call to the handler of its path, answering for a path nobody serves or a handler that throws.</summary>
    /// <param name="call">The call.</param>
    private void Serve(DBusMessage call)
    {
        var request = new DBusRequest(this, call);
        try
        {
            if (FindHandler(call.Path) is { } handler)
            {
                handler.Handle(request);
            }
            else
            {
                request.ReplyError(DBusProtocol.UnknownObjectError, $"There is no object at {call.Path}.");
            }
        }
        catch (Exception ex)
        {
            // A handler that throws answers with an error, so the caller is not left waiting and the connection stays up.
            if (!request.ReplySent)
            {
                request.ReplyError(DBusProtocol.FailedError, ex.Message);
            }
        }
        finally
        {
            call.Dispose();
        }
    }

    /// <summary>Finds the handler of a path.</summary>
    /// <param name="path">The path a call names.</param>
    /// <returns>The first handler that serves it, or <see langword="null"/>.</returns>
    private DBusMethodHandler? FindHandler(string path)
    {
        foreach (var handler in Volatile.Read(ref _handlers))
        {
            if (handler.Serves(path))
            {
                return handler;
            }
        }

        return null;
    }

    /// <summary>Drops a subscription.</summary>
    /// <param name="subscription">The subscription.</param>
    private void Remove(DBusSignalSubscription subscription)
    {
        lock (_gate)
        {
            _subscriptions = Array.FindAll(_subscriptions, other => other != subscription);
        }
    }

    /// <summary>Queues a message to be sent, dropping it when the connection is closed.</summary>
    /// <param name="message">The message.</param>
    /// <returns><see langword="false"/> when it was dropped.</returns>
    private bool Enqueue(DBusOutgoingMessage message)
    {
        if (_outgoing.Writer.TryWrite(message))
        {
            return true;
        }

        message.Dispose();
        return false;
    }

    /// <summary>Gives the next serial; serials only need to differ among the calls waiting, so wrapping round is harmless.</summary>
    /// <returns>The serial.</returns>
    private uint NextSerial() => unchecked((uint)Interlocked.Increment(ref _serial));

    /// <summary>Makes the failure for using a closed connection.</summary>
    /// <returns>The failure.</returns>
    private IOException Closed() => new("The connection to the bus is closed.", _closed);

    /// <summary>
    /// Closes the connection once: stops sending, closes the socket, which ends the read, drops the messages not yet sent, fails the
    /// calls still waiting and ends the subscriptions.
    /// </summary>
    /// <param name="reason">Why.</param>
    private void Close(IOException reason)
    {
        DBusPendingCall[] calls;
        DBusSignalSubscription[] subscriptions;
        DBusSocket? socket;
        lock (_gate)
        {
            if (_closed is not null)
            {
                return;
            }

            _closed = reason;
            calls = [.. _pending.Values];
            _pending.Clear();
            subscriptions = _subscriptions;
            _subscriptions = [];
            _handlers = [];
            socket = _socket;
        }

        _ = _outgoing.Writer.TryComplete();
        socket?.Abort();
        while (_outgoing.Reader.TryRead(out var unsent))
        {
            unsent.Dispose();
        }

        foreach (var call in calls)
        {
            call.Fail(new("The connection to the bus closed before the reply came.", reason));
        }

        foreach (var subscription in subscriptions)
        {
            subscription.End(reason);
        }
    }
}
