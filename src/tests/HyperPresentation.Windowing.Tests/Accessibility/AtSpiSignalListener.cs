// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Collects the AT-SPI event signals that arrive on a connection, the way a screen reader listens for them.</summary>
[DebuggerDisplay("AtSpiSignalListener: {_signals.Count} signals")]
internal sealed class AtSpiSignalListener
{
    /// <summary>How often a test looks for a signal, in milliseconds.</summary>
    private const int CheckMilliseconds = 10;

    /// <summary>The longest a test waits for a signal.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The signals received, oldest first.</summary>
    private readonly ConcurrentQueue<AtSpiSignal> _signals = new();

    /// <summary>Starts listening for the signals that match a rule.</summary>
    /// <param name="client">The connection that listens.</param>
    /// <param name="rule">The signals wanted.</param>
    /// <returns>The listener.</returns>
    internal static async Task<AtSpiSignalListener> StartAsync(DBusConnection client, MatchRule rule)
    {
        var listener = new AtSpiSignalListener();
        _ = await client.AddMatchAsync(rule, ReadEvent, listener.Collect, false).ConfigureAwait(false);
        return listener;
    }

    /// <summary>Waits for a signal of a name.</summary>
    /// <param name="member">The signal's name.</param>
    /// <returns>The first signal of that name that arrives.</returns>
    internal async Task<AtSpiSignal> NextAsync(string member)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(CheckMilliseconds));
        while (true)
        {
            while (_signals.TryDequeue(out var signal))
            {
                if (signal.Member == member)
                {
                    return signal;
                }
            }

            _ = await timer.WaitForNextTickAsync(timeout.Token).ConfigureAwait(false);
        }
    }

    /// <summary>Collects the signals that arrive before a marker signal.</summary>
    /// <param name="marker">The name of the marker signal, which the test sends last.</param>
    /// <returns>The signals before the marker, oldest first.</returns>
    internal async Task<List<AtSpiSignal>> CollectUntilAsync(string marker)
    {
        var found = new List<AtSpiSignal>();
        using var timeout = new CancellationTokenSource(Timeout);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(CheckMilliseconds));
        while (true)
        {
            while (_signals.TryDequeue(out var signal))
            {
                if (signal.Member == marker)
                {
                    return found;
                }

                found.Add(signal);
            }

            _ = await timer.WaitForNextTickAsync(timeout.Token).ConfigureAwait(false);
        }
    }

    /// <summary>Reads the body of an AT-SPI event signal.</summary>
    /// <param name="message">The signal.</param>
    /// <param name="state">Not used.</param>
    /// <returns>What the signal says.</returns>
    private static AtSpiSignal ReadEvent(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        var detail = reader.ReadString();
        var first = reader.ReadInt32();
        var second = reader.ReadInt32();
        var value = reader.ReadVariantValue();
        var text = value.Type == VariantValueType.String ? value.GetString() : string.Empty;
        return new(message.PathAsString ?? string.Empty, message.InterfaceAsString ?? string.Empty, message.MemberAsString ?? string.Empty, detail, first, second, text);
    }

    /// <summary>Keeps a signal.</summary>
    /// <param name="notification">The signal.</param>
    private void Collect(Notification<AtSpiSignal> notification)
    {
        if (notification.HasValue)
        {
            _signals.Enqueue(notification.Value!);
        }
    }
}
