// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Talks to a Chromium started with a debugging port, in the browser's own debugging protocol, to count which JavaScript a page runs.
/// The counting starts before the page is opened, so a script is counted from its first line.
/// </summary>
internal sealed class ChromiumSession : IAsyncDisposable
{
    /// <summary>The file Chromium writes in its profile once its debugging port is open: the port, then the path of its socket.</summary>
    private const string PortFile = "DevToolsActivePort";

    /// <summary>How many failed reads to retry before reporting a persistent I/O error.</summary>
    private const int PortReadRetries = 20;

    /// <summary>What the address of a script that was imported from its own text starts with. The page's modules are imported so.</summary>
    private const string ModuleAddress = "data:text/javascript;base64,";

    /// <summary>The member of an answer that holds what was asked for. A coverage answer holds one of the same name inside it.</summary>
    private const string Answer = "result";

    /// <summary>The parameters of a call that takes none.</summary>
    private const string NoParameters = "{}";

    /// <summary>The bytes read from the socket at a time.</summary>
    private const int ReadBytes = 64 * 1024;

    /// <summary>How long is waited between looks for something the browser has not done yet.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromMilliseconds(50);

    /// <summary>The socket to the browser.</summary>
    private readonly ClientWebSocket _socket;

    /// <summary>The page's session, which each call to the page names.</summary>
    private string _session = string.Empty;

    /// <summary>The number of the last call, which its answer carries.</summary>
    private int _calls;

    /// <summary>The file box of the file chooser the page last opened, until it is taken.</summary>
    private int? _fileBox;

    /// <summary>Initializes a new instance of the <see cref="ChromiumSession"/> class.</summary>
    /// <param name="socket">The connected socket, which the session now owns.</param>
    private ChromiumSession(ClientWebSocket socket) => _socket = socket;

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        _socket.Dispose();
        return ValueTask.CompletedTask;
    }

    /// <summary>Waits for Chromium to publish both lines of its debugging address.</summary>
    /// <param name="file">The port file in the browser's profile.</param>
    /// <param name="cancellationToken">Ends the wait when the browser exits or the page times out.</param>
    /// <returns>The port number and the browser socket path.</returns>
    internal static async Task<string[]> ReadPortFileAsync(string file, CancellationToken cancellationToken)
    {
        using var looks = new PeriodicTimer(Look);
        var failures = 0;
        while (true)
        {
            if (File.Exists(file))
            {
                try
                {
                    var lines = await File.ReadAllLinesAsync(file, cancellationToken).ConfigureAwait(false);
                    if (lines.Length > 1)
                    {
                        return lines;
                    }
                }
                catch (IOException) when (failures < PortReadRetries)
                {
                    // Chromium can still hold the file open for writing when its name first appears on Windows.
                    failures++;
                }
            }

            _ = await looks.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Connects to a Chromium that was started with a debugging port and a profile folder.</summary>
    /// <param name="profile">The browser's profile folder.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>The session.</returns>
    internal static async Task<ChromiumSession> ConnectAsync(string profile, CancellationToken cancellationToken)
    {
        var lines = await ReadPortFileAsync(Path.Combine(profile, PortFile), cancellationToken).ConfigureAwait(false);
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(new($"ws://127.0.0.1:{lines[0]}{lines[1]}"), cancellationToken).ConfigureAwait(false);
            return new(socket);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>Starts counting what the browser's page runs, then sends the page to an address.</summary>
    /// <param name="address">The page's address.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>A task that completes when the page has been sent there. It has not loaded yet.</returns>
    internal async Task CountAndOpenAsync(string address, CancellationToken cancellationToken)
    {
        var target = await FindPageAsync(cancellationToken).ConfigureAwait(false);
        using (var attached = await CallAsync("Target.attachToTarget", $$"""{"targetId":"{{target}}","flatten":true}""", cancellationToken).ConfigureAwait(false))
        {
            _session = attached.RootElement.GetProperty(Answer).GetProperty("sessionId").GetString()!;
        }

        using var enabled = await CallAsync("Profiler.enable", NoParameters, cancellationToken).ConfigureAwait(false);
        using var counting = await CallAsync("Profiler.startPreciseCoverage", """{"callCount":true,"detailed":true}""", cancellationToken).ConfigureAwait(false);

        // The browser answers this only once the page's server has answered it, and the server is not serving yet. So the answer
        // is not waited for: it is passed over when the next call waits for its own.
        await SendAsync("Page.navigate", $$"""{"url":"{{JavaScriptEncoder.Default.Encode(address)}}"}""", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads what the page ran of each module it imported from the module's own text.</summary>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>The modules.</returns>
    internal async Task<List<RanScript>> TakeCountsAsync(CancellationToken cancellationToken)
    {
        using var taken = await CallAsync("Profiler.takePreciseCoverage", NoParameters, cancellationToken).ConfigureAwait(false);
        var scripts = new List<RanScript>();
        foreach (var script in taken.RootElement.GetProperty(Answer).GetProperty(Answer).EnumerateArray())
        {
            var address = script.GetProperty("url").GetString() ?? string.Empty;
            if (!address.StartsWith(ModuleAddress, StringComparison.Ordinal))
            {
                continue;
            }

            var counted = new List<CoveredRange>();
            foreach (var function in script.GetProperty("functions").EnumerateArray())
            {
                foreach (var range in function.GetProperty("ranges").EnumerateArray())
                {
                    counted.Add(new(range.GetProperty("startOffset").GetInt32(), range.GetProperty("endOffset").GetInt32(), range.GetProperty("count").GetInt32()));
                }
            }

            scripts.Add(new(Encoding.UTF8.GetString(Convert.FromBase64String(address[ModuleAddress.Length..])), counted));
        }

        return scripts;
    }

    /// <summary>
    /// Makes one call and waits for its answer. What the browser says of its own accord in between is passed over, but for a file
    /// chooser opening, which is kept for <see cref="TakeFileChooser"/>.
    /// </summary>
    /// <param name="method">The method's name.</param>
    /// <param name="parameters">The method's parameters, as JSON.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The answer, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">The browser refused the call.</exception>
    internal async Task<JsonDocument> CallAsync(string method, string parameters, CancellationToken cancellationToken)
    {
        var call = await SendAsync(method, parameters, cancellationToken).ConfigureAwait(false);
        while (true)
        {
            var answer = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (!answer.RootElement.TryGetProperty("id", out var id) || id.GetInt32() != call)
            {
                NoteFileChooser(answer.RootElement);
                answer.Dispose();
                continue;
            }

            if (answer.RootElement.TryGetProperty("error", out var error))
            {
                var reason = error.ToString();
                answer.Dispose();
                throw new InvalidOperationException($"Chromium refused {method}: {reason}");
            }

            return answer;
        }
    }

    /// <summary>Takes the file box of the file chooser the page last opened, once.</summary>
    /// <returns>The box's node in the browser, or <see langword="null"/> when no chooser opened since the last take.</returns>
    internal int? TakeFileChooser()
    {
        var box = _fileBox;
        _fileBox = null;
        return box;
    }

    /// <summary>Waits for the browser's first page, which it makes a moment after it starts.</summary>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The page's id.</returns>
    private async Task<string> FindPageAsync(CancellationToken cancellationToken)
    {
        using var looks = new PeriodicTimer(Look);
        while (true)
        {
            using var targets = await CallAsync("Target.getTargets", NoParameters, cancellationToken).ConfigureAwait(false);
            foreach (var target in targets.RootElement.GetProperty(Answer).GetProperty("targetInfos").EnumerateArray())
            {
                if (target.GetProperty("type").GetString() == "page")
                {
                    return target.GetProperty("targetId").GetString()!;
                }
            }

            _ = await looks.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Keeps the file box the browser names when it says a file chooser opened.</summary>
    /// <param name="said">What the browser said of its own accord.</param>
    private void NoteFileChooser(JsonElement said)
    {
        if (said.TryGetProperty("method", out var method) && method.GetString() == "Page.fileChooserOpened")
        {
            _fileBox = said.GetProperty("params").GetProperty("backendNodeId").GetInt32();
        }
    }

    /// <summary>Sends one call.</summary>
    /// <param name="method">The method's name.</param>
    /// <param name="parameters">The method's parameters, as JSON.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The call's number, which its answer carries.</returns>
    private async Task<int> SendAsync(string method, string parameters, CancellationToken cancellationToken)
    {
        var call = ++_calls;
        var session = _session.Length == 0 ? string.Empty : $",\"sessionId\":\"{_session}\"";
        var message = string.Create(CultureInfo.InvariantCulture, $"{{\"id\":{call},\"method\":\"{method}\",\"params\":{parameters}{session}}}");
        await _socket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, endOfMessage: true, cancellationToken).ConfigureAwait(false);
        return call;
    }

    /// <summary>Reads one whole message from the browser.</summary>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The message.</returns>
    private async Task<JsonDocument> ReadAsync(CancellationToken cancellationToken)
    {
        var message = new MemoryStream();
        await using (message.ConfigureAwait(false))
        {
            var buffer = new byte[ReadBytes];
            ValueWebSocketReceiveResult read;
            do
            {
                read = await _socket.ReceiveAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                await message.WriteAsync(buffer.AsMemory(0, read.Count), cancellationToken).ConfigureAwait(false);
            }
            while (!read.EndOfMessage);

            // The document copies what it reads, so it outlives the stream.
            return JsonDocument.Parse(message.ToArray());
        }
    }
}
