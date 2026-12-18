// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>
/// A bus the test scripts, on a Unix socket in a new temporary folder: it accepts the client, answers its sign-in as the test says,
/// and sends whatever bytes the test gives it, including messages a real bus would never pass on.
/// </summary>
[DebuggerDisplay("FakeBus: {Address}")]
internal sealed class FakeBus : IAsyncDisposable
{
    /// <summary>The unique name the fake bus gives the client.</summary>
    internal const string ClientName = ":1.7";

    /// <summary>The longest the fake bus waits for the client.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>How long the fake bus waits between checks for a waiting client.</summary>
    private static readonly TimeSpan AcceptPoll = TimeSpan.FromMilliseconds(5);

    /// <summary>The folder that holds the socket.</summary>
    private readonly DirectoryInfo _folder;

    /// <summary>The listening socket.</summary>
    private readonly Socket _listener;

    /// <summary>Stops every wait once the time is up.</summary>
    private readonly CancellationTokenSource _timeout = new(Timeout);

    /// <summary>The serial of the next message the fake bus sends.</summary>
    private uint _serial;

    /// <summary>Initializes a new instance of the <see cref="FakeBus"/> class.</summary>
    /// <param name="folder">The folder that holds the socket.</param>
    /// <param name="listener">The listening socket.</param>
    private FakeBus(DirectoryInfo folder, Socket listener)
    {
        _folder = folder;
        _listener = listener;
        Address = $"unix:path={Path.Combine(folder.FullName, "bus")}";
    }

    /// <summary>Gets the bus address.</summary>
    internal string Address { get; }

    /// <summary>Gets the client's socket, once accepted.</summary>
    internal Socket? Client { get; private set; }

    /// <summary>Gets the token that stops every wait once the time is up.</summary>
    internal CancellationToken Token => _timeout.Token;

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Client?.Dispose();
        _listener.Dispose();
        _timeout.Dispose();
        _folder.Delete(true);
        return ValueTask.CompletedTask;
    }

    /// <summary>Starts listening.</summary>
    /// <returns>The fake bus.</returns>
    internal static FakeBus Start()
    {
        var folder = Directory.CreateTempSubdirectory("hp-fake-bus-");
        var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(Path.Combine(folder.FullName, "bus")));
        listener.Listen(1);
        return new(folder, listener);
    }

    /// <summary>Accepts the client once it is waiting.</summary>
    /// <returns>A task that completes once it has connected.</returns>
    internal async Task AcceptAsync()
    {
        // Socket.AcceptAsync uses AcceptEx on Windows, and wine-staging's AF_UNIX support never completes AcceptEx on a Unix
        // socket. This waits for the client to be queued and takes it with a plain accept, which works on every host.
        while (!_listener.Poll(0, SelectMode.SelectRead))
        {
            await Task.Delay(AcceptPoll, Token).ConfigureAwait(false);
        }

        Client = TakeQueuedClient();
    }

    /// <summary>Reads the zero byte and the request to sign in.</summary>
    /// <returns>The request's line.</returns>
    /// <exception cref="InvalidDataException">The client did not send the zero byte first.</exception>
    internal async Task<string> ReadSignInAsync()
    {
        var zero = await ReadByteAsync().ConfigureAwait(false);
        return zero == 0 ? await ReadLineAsync().ConfigureAwait(false) : throw new InvalidDataException("The client did not send a zero first.");
    }

    /// <summary>Reads one line the client sends while signing in.</summary>
    /// <returns>The line, without its end.</returns>
    internal async Task<string> ReadLineAsync()
    {
        var line = new StringBuilder();
        while (true)
        {
            var next = (char)await ReadByteAsync().ConfigureAwait(false);
            if (next == '\n' && line.Length > 0 && line[^1] == '\r')
            {
                return line.ToString(0, line.Length - 1);
            }

            _ = line.Append(next);
        }
    }

    /// <summary>Sends text as it is.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes once it is sent.</returns>
    internal Task SendTextAsync(string text) => SendAsync(Encoding.ASCII.GetBytes(text));

    /// <summary>Sends bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>A task that completes once they are sent.</returns>
    internal async Task SendAsync(byte[] bytes)
    {
        var sent = 0;
        while (sent < bytes.Length)
        {
            sent += await Client!.SendAsync(bytes.AsMemory(sent), SocketFlags.None, Token).ConfigureAwait(false);
        }
    }

    /// <summary>Accepts the client, signs it in as a real bus does, and answers its <c>Hello</c>.</summary>
    /// <returns>A task that completes once the client has its name.</returns>
    internal async Task GreetAsync()
    {
        await AcceptAsync().ConfigureAwait(false);
        _ = await ReadSignInAsync().ConfigureAwait(false);
        await SendTextAsync("DATA\r\n").ConfigureAwait(false);
        _ = await ReadLineAsync().ConfigureAwait(false);
        await SendTextAsync("OK 0123456789abcdef\r\n").ConfigureAwait(false);
        _ = await ReadLineAsync().ConfigureAwait(false);
        using var hello = await ReceiveAsync().ConfigureAwait(false);
        await ReplyAsync(hello, ClientName).ConfigureAwait(false);
    }

    /// <summary>Receives the next message the client sends.</summary>
    /// <returns>The message, which the caller disposes.</returns>
    internal async Task<DBusMessage> ReceiveAsync()
    {
        var header = new byte[DBusProtocol.FixedHeaderLength];
        await FillAsync(header).ConfigureAwait(false);
        var whole = new byte[DBusSocket.MessageLength(header)];
        header.CopyTo(whole, 0);
        await FillAsync(whole.AsMemory(header.Length)).ConfigureAwait(false);
        return WireMessages.Read(whole);
    }

    /// <summary>Answers a call, with one string or nothing.</summary>
    /// <param name="call">The call.</param>
    /// <param name="text">The string, or <see langword="null"/> for an empty reply.</param>
    /// <returns>A task that completes once the reply is sent.</returns>
    internal Task ReplyAsync(DBusMessage call, string? text) => SendAsync(WireMessages.Bytes(Reply(call, text), NextSerial()));

    /// <summary>Gives the serial of the next message the fake bus sends.</summary>
    /// <returns>The serial.</returns>
    internal uint NextSerial() => ++_serial;

    /// <summary>Writes a reply to a call, with one string or nothing.</summary>
    /// <param name="call">The call.</param>
    /// <param name="text">The string, or <see langword="null"/>.</param>
    /// <returns>The reply.</returns>
    private static DBusOutgoingMessage Reply(DBusMessage call, string? text)
    {
        using var writer = DBusMessageWriter.Reply(call, text is null ? null : DBusProtocol.StringSignature);
        if (text is not null)
        {
            writer.WriteString(text);
        }

        return writer.CreateMessage();
    }

    /// <summary>Takes the client that is already waiting, so it returns at once. Wine's AF_UNIX support completes this plain accept but never an overlapped one (Wine bug 60204).</summary>
    /// <returns>The client's socket.</returns>
    private Socket TakeQueuedClient() => _listener.Accept();

    /// <summary>Reads one byte.</summary>
    /// <returns>The byte.</returns>
    private async Task<byte> ReadByteAsync()
    {
        var one = new byte[1];
        await FillAsync(one).ConfigureAwait(false);
        return one[0];
    }

    /// <summary>Receives until a buffer is full.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>A task that completes once it is full.</returns>
    /// <exception cref="IOException">The client closed the connection first.</exception>
    private async Task FillAsync(Memory<byte> buffer)
    {
        var filled = 0;
        while (filled < buffer.Length)
        {
            var count = await Client!.ReceiveAsync(buffer[filled..], SocketFlags.None, Token).ConfigureAwait(false);
            filled += count > 0 ? count : throw new IOException("The client closed the connection.");
        }
    }
}
