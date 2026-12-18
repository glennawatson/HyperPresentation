// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Passes an X client's connections on to the test server, and can stop doing so, which is what a hung server looks like, slow down, or
/// hang up. The test server itself is left alone.
/// </summary>
[DebuggerDisplay("X11Proxy: {DisplayName}")]
internal sealed class X11Proxy : IDisposable
{
    /// <summary>The port of X display 0.</summary>
    private const int FirstDisplayPort = 6000;

    /// <summary>The bytes passed on at once.</summary>
    private const int ChunkSize = 64 * 1024;

    /// <summary>Accepts the clients.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>Ends the pumps.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The sockets of the connections.</summary>
    private readonly List<Socket> _sockets = [];

    /// <summary>The test server's socket.</summary>
    private readonly string _server;

    /// <summary>Completes when forwarding may go on.</summary>
    private volatile TaskCompletionSource _gate = Completed();

    /// <summary>How long each chunk is held back, in milliseconds.</summary>
    private int _delay;

    /// <summary>The connections still taken.</summary>
    private int _taken = int.MaxValue;

    /// <summary>The chunks still passed on from clients before every connection is closed.</summary>
    private int _requests = int.MaxValue;

    /// <summary>Initializes a new instance of the <see cref="X11Proxy"/> class.</summary>
    /// <param name="display">The test server's display, such as <c>:5</c>.</param>
    internal X11Proxy(string display)
    {
        _server = $"/tmp/.X11-unix/X{display.AsSpan(1)}";
        _listener.Start();
        var number = ((IPEndPoint)_listener.LocalEndpoint).Port - FirstDisplayPort;
        DisplayName = string.Create(CultureInfo.InvariantCulture, $"127.0.0.1:{number}");
        _ = AcceptAsync();
    }

    /// <summary>Gets the display a client opens to go through the proxy.</summary>
    internal string DisplayName { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _stop.Cancel();
        _listener.Dispose();
        HangUp();
        _stop.Dispose();
    }

    /// <summary>Stops passing anything on, in either direction.</summary>
    internal void Stall() => _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Passes on again what a stall held back.</summary>
    internal void Resume() => _ = _gate.TrySetResult();

    /// <summary>Takes only so many more connections and closes the rest at once, then hangs up, as a server does that goes or restarts.</summary>
    /// <param name="more">The connections still taken.</param>
    internal void Restart(int more)
    {
        Volatile.Write(ref _taken, more);
        HangUp();
        Resume();
    }

    /// <summary>Hangs up in place of passing on what clients send after so many chunks, as a server that goes while it is asked does.</summary>
    /// <param name="chunks">The chunks still passed on.</param>
    internal void CutAfter(int chunks) => Volatile.Write(ref _requests, chunks);

    /// <summary>Holds every chunk back for a while.</summary>
    /// <param name="milliseconds">How long.</param>
    internal void Slow(int milliseconds) => Volatile.Write(ref _delay, milliseconds);

    /// <summary>Closes every connection, as a server that exits does.</summary>
    internal void HangUp()
    {
        lock (_sockets)
        {
            foreach (var socket in _sockets)
            {
                socket.Dispose();
            }

            _sockets.Clear();
        }
    }

    /// <summary>Makes an open gate.</summary>
    /// <returns>The gate.</returns>
    private static TaskCompletionSource Completed()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        gate.SetResult();
        return gate;
    }

    /// <summary>Accepts clients until the proxy is disposed.</summary>
    /// <returns>A task.</returns>
    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptSocketAsync(_stop.Token).ConfigureAwait(false);
                if (TryRefuse(client))
                {
                    continue;
                }

                var server = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                await server.ConnectAsync(new UnixDomainSocketEndPoint(_server), _stop.Token).ConfigureAwait(false);
                lock (_sockets)
                {
                    _sockets.Add(client);
                    _sockets.Add(server);
                }

                _ = PumpAsync(client, server, true);
                _ = PumpAsync(server, client, false);
            }
        }
        catch (Exception error) when (error is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // The proxy is closing.
        }
    }

    /// <summary>Closes a connection at once when no more are taken.</summary>
    /// <param name="client">The connection.</param>
    /// <returns>Whether it was closed.</returns>
    private bool TryRefuse(Socket client)
    {
        if (Interlocked.Decrement(ref _taken) >= 0)
        {
            return false;
        }

        client.Dispose();
        return true;
    }

    /// <summary>Passes one direction on.</summary>
    /// <param name="from">Read from.</param>
    /// <param name="to">Written to.</param>
    /// <param name="fromClient">Whether it carries what a client sends.</param>
    /// <returns>A task.</returns>
    private async Task PumpAsync(Socket from, Socket to, bool fromClient)
    {
        var buffer = new byte[ChunkSize];
        try
        {
            var token = _stop.Token;
            while (await from.ReceiveAsync(buffer, token).ConfigureAwait(false) is > 0 and var count)
            {
                await Task.Delay(Volatile.Read(ref _delay), token).ConfigureAwait(false);
                await _gate.Task.WaitAsync(token).ConfigureAwait(false);
                if (fromClient && Interlocked.Decrement(ref _requests) < 0)
                {
                    HangUp();
                    return;
                }

                for (var sent = 0; sent < count;)
                {
                    sent += await to.SendAsync(buffer.AsMemory(sent, count - sent), token).ConfigureAwait(false);
                }
            }

            to.Dispose();
        }
        catch (Exception error) when (error is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // One end went away, or the proxy is closing.
        }
    }
}
