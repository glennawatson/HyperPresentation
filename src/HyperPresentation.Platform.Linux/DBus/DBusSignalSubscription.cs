// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Hands the signals that fit a rule to a receiver until disposed, and tells it once if the connection closes or the receiver fails.</summary>
[DebuggerDisplay("DBusSignalSubscription: {Rule}")]
public sealed class DBusSignalSubscription : IDisposable
{
    /// <summary>The connection the signals come in on.</summary>
    private readonly DBusConnection _connection;

    /// <summary>Reads one signal, before it returns.</summary>
    private readonly Action<DBusMessage> _received;

    /// <summary>Told once why no more signals will come.</summary>
    private readonly Action<Exception> _ended;

    /// <summary>1 once ended or disposed.</summary>
    private int _done;

    /// <summary>Initializes a new instance of the <see cref="DBusSignalSubscription"/> class.</summary>
    /// <param name="connection">The connection the signals come in on.</param>
    /// <param name="rule">The signals wanted.</param>
    /// <param name="received">Reads one signal, before it returns.</param>
    /// <param name="ended">Told once why no more signals will come.</param>
    /// <exception cref="ArgumentNullException">A reference argument is <see langword="null"/>.</exception>
    public DBusSignalSubscription(DBusConnection connection, DBusMatchRule rule, Action<DBusMessage> received, Action<Exception> ended)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(received);
        ArgumentNullException.ThrowIfNull(ended);
        _connection = connection;
        Rule = rule;
        _received = received;
        _ended = ended;
    }

    /// <summary>Gets the signals wanted.</summary>
    public DBusMatchRule Rule { get; }

    /// <summary>Stops the signals and asks the bus to stop sending them.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _done, 1) != 0)
        {
            return;
        }

        _connection.Unsubscribe(this);
    }

    /// <summary>Hands a signal to the receiver when it fits; a receiver that throws ends the subscription with the failure.</summary>
    /// <param name="signal">The signal, disposed after every subscription has read it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="signal"/> is <see langword="null"/>.</exception>
    public void Deliver(DBusMessage signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        if (Volatile.Read(ref _done) != 0 || !Rule.Matches(signal))
        {
            return;
        }

        try
        {
            _received(signal);
        }
        catch (Exception ex)
        {
            // The receiver reads data another program sent; its failure ends this subscription and not the whole connection.
            if (Interlocked.Exchange(ref _done, 1) == 0)
            {
                _connection.Unsubscribe(this);
                _ended(ex);
            }
        }
    }

    /// <summary>Tells the receiver once that no more signals will come, after the connection has dropped the subscription.</summary>
    /// <param name="reason">Why.</param>
    /// <exception cref="ArgumentNullException"><paramref name="reason"/> is <see langword="null"/>.</exception>
    public void End(Exception reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        if (Interlocked.Exchange(ref _done, 1) == 0)
        {
            _ended(reason);
        }
    }
}
