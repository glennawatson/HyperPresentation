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

    /// <summary>The status of an answer with nothing in it.</summary>
    private const int NoContent = 204;

    /// <summary>The status of a file that is not there.</summary>
    private const int NotFound = 404;

    /// <summary>Starts a listener on a port of this machine that nothing else has.</summary>
    /// <returns>The listener and the address of its root, which ends in a slash.</returns>
    internal static (HttpListener Listener, string Address) Start()
    {
        // The system picks the port, and the listener takes it straight after.
        int port;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        var address = $"http://127.0.0.1:{port}/";
        var listener = new HttpListener();
        listener.Prefixes.Add(address);
        listener.Start();
        return (listener, address);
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

    /// <summary>Answers requests for the page's files until the page posts its report.</summary>
    /// <param name="listener">The listener.</param>
    /// <param name="root">The folder that is served.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The report.</returns>
    internal static async Task<string> ServeUntilReportedAsync(HttpListener listener, string root, CancellationToken cancellationToken)
    {
        while (true)
        {
            var context = await listener.GetContextAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
            var path = context.Request.Url?.AbsolutePath ?? string.Empty;
            if (path == ReportPath)
            {
                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                var report = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
                context.Response.StatusCode = NoContent;
                context.Response.Close();
                return report;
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
