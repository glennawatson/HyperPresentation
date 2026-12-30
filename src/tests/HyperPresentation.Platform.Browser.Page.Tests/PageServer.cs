// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>Serves the published page to a browser on this machine and takes the report the page sends back.</summary>
internal static class PageServer
{
    /// <summary>The path the page posts its report to.</summary>
    private const string ReportPath = "/report";

    /// <summary>The path the page posts the name of each check to as it starts it.</summary>
    private const string ProgressPath = "/progress";

    /// <summary>The status of an answer with nothing in it.</summary>
    private const int NoContent = 204;

    /// <summary>The path the page posts a request for a person's input to.</summary>
    private const string InputPath = "/input";

    /// <summary>The header of a request the server makes fail, as a network that is down does.</summary>
    private const string NetworkDownHeader = "X-HyperPresentation-Network-Down";

    /// <summary>An address on this machine that nothing listens on: port 1 is kept for a service no system runs.</summary>
    private const string ClosedPort = "http://127.0.0.1:1/network-down";

    /// <summary>The status that sends a request on to another address with its method kept.</summary>
    private const int TemporaryRedirect = 307;

    /// <summary>The status of input that was made.</summary>
    private const int Succeeded = 200;

    /// <summary>The status of input the browser did not take, with the reason as the answer.</summary>
    private const int Failed = 500;

    /// <summary>The status that says the test has no way to make input in this browser.</summary>
    private const int NotImplemented = 501;

    /// <summary>The status of a file that is not there.</summary>
    private const int NotFound = 404;

    /// <summary>The times a port is asked for before the listener gives up.</summary>
    private const int PortTries = 10;

    /// <summary>Starts a listener on a port of this machine that nothing else has.</summary>
    /// <returns>The listener and the address of its root, which ends in a slash.</returns>
    internal static (HttpListener Listener, string Address) Start()
    {
        // The system picks the port, and the listener takes it straight after. Another run may be given the same port in between,
        // since several browsers and both frameworks start at once, so a port that was taken is asked for again.
        var attempt = 0;
        while (true)
        {
            attempt++;
            int port;
            using (var probe = new TcpListener(IPAddress.Loopback, 0))
            {
                probe.Start();
                port = ((IPEndPoint)probe.LocalEndpoint).Port;
            }

            var address = $"http://127.0.0.1:{port}/";
            var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add(address);
                listener.Start();
                return (listener, address);
            }
            catch (HttpListenerException) when (attempt < PortTries)
            {
                listener.Close();
            }
        }
    }

    /// <summary>Gets the content type a browser needs for a file, most of all to compile WebAssembly as it arrives.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The content type.</returns>
    internal static string ContentTypeOf(string file) => Path.GetExtension(file) switch
    {
        ".html" => "text/html",
        ".js" => "text/javascript",
        ".wasm" => "application/wasm",
        ".json" => "application/json",
        ".webmanifest" => "application/manifest+json",
        ".ico" => "image/x-icon",
        ".png" => "image/png",
        ".svg" => "image/svg+xml",
        _ => "application/octet-stream",
    };

    /// <summary>Finds the file a request asks for.</summary>
    /// <param name="root">The folder that is served.</param>
    /// <param name="path">The path of the request.</param>
    /// <returns>The file, or <see langword="null"/> when it is not there or is outside the folder.</returns>
    internal static string? FileOf(string root, string path)
    {
        var file = Path.GetFullPath(Path.Combine(root, path.TrimStart('/')));
        return file.StartsWith(root, StringComparison.Ordinal) && File.Exists(file) ? file : null;
    }

    /// <summary>
    /// Makes the input the page asked for and answers with what it gave. The answer says so when the test cannot make input in this
    /// browser, and when the input failed, with the reason.
    /// </summary>
    /// <param name="context">The page's request, whose body is the command.</param>
    /// <param name="input">Makes the input, or <see langword="null"/> when the test has no way to.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>A task that completes when the page was answered.</returns>
    internal static async Task AnswerInputAsync(HttpListenerContext context, Func<string, CancellationToken, Task<string>>? input, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
        var request = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        var (status, answer) = (NotImplemented, string.Empty);
        if (input is not null)
        {
            try
            {
                (status, answer) = (Succeeded, await input(request, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception error) when (error is InvalidOperationException or FormatException or IOException)
            {
                (status, answer) = (Failed, error.Message);
            }
        }

        var bytes = Encoding.UTF8.GetBytes(answer);
        context.Response.StatusCode = status;
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        context.Response.Close();
    }

    /// <summary>Answers requests for the page's files, and for input, until the page posts its report.</summary>
    /// <param name="listener">The listener.</param>
    /// <param name="root">The folder that is served.</param>
    /// <param name="input">Makes the input of a person the page asks for, or <see langword="null"/> when the test has no way to make it in this browser.</param>
    /// <param name="watch">Is told each sign of life of the page, and ends the wait when the page is silent too long.</param>
    /// <returns>The report.</returns>
    internal static async Task<string> ServeUntilReportedAsync(HttpListener listener, string root, Func<string, CancellationToken, Task<string>>? input, PageWatch watch)
    {
        var cancellationToken = watch.Token;
        while (true)
        {
            var context = await listener.GetContextAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
            var path = context.Request.Url?.AbsolutePath ?? string.Empty;
            if (path == ProgressPath)
            {
                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                watch.StartedCheck(await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false));
                context.Response.StatusCode = NoContent;
                context.Response.Close();
                continue;
            }

            watch.Heard($"asked for {path}");
            if (path == InputPath)
            {
                await AnswerInputAsync(context, input, cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (path == ReportPath)
            {
                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                var report = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
                context.Response.StatusCode = NoContent;
                context.Response.Close();
                return report;
            }

            // A request that says the network is down is sent on to a port nothing listens on, so the browser's fetch fails as it
            // does with no network. The listener cannot simply drop the request: its abort still answers the client.
            if (context.Request.Headers[NetworkDownHeader] is not null)
            {
                context.Response.StatusCode = TemporaryRedirect;
                context.Response.RedirectLocation = ClosedPort;
                context.Response.Close();
                continue;
            }

            if (FileOf(root, path) is not { } file)
            {
                context.Response.StatusCode = NotFound;
                context.Response.Close();
                continue;
            }

            var bytes = await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
            context.Response.ContentType = ContentTypeOf(file);
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            context.Response.Close();
        }
    }
}
