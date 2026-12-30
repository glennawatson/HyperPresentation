#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property IsAotCompatible=false
#:property PublishAot=false
#:include Shared/ScriptProcess.cs
#:include ../tests/HyperPresentation.Platform.Browser.Page.Tests/PageBrowser.cs
#:include ../tests/HyperPresentation.Platform.Browser.Page.Tests/PageBrowsers.cs
#:include ../tests/HyperPresentation.Platform.Browser.Page.Tests/PageServer.cs
#:include ../tests/HyperPresentation.Platform.Browser.Page.Tests/PageWatch.cs

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using HyperPresentation.Platform.Browser.Page.Tests;

// Opens a published browser app in a browser with an empty cache, several times, and says how long each start took: until the
// last file arrived, until the program ran, and until the first frame was shown. The app's own marks in the page's timeline say
// when the last two happened. Files are served with Brotli where the build made a copy, as a web server would.
const string Usage = "dotnet run --file src/tools/MeasureBrowserStartup.cs -- <chromium|firefox> <published wwwroot> [--loads n] [--seconds n] [--echo text in a console line]";

const string DefaultLoads = "5";

const string DefaultSeconds = "90";

const int MinimumArguments = 2;

const int Missing = 404;

// What the tool adds to the page: it waits for the first frame's mark and sends the timeline.
const string Reporter = """
    <script type="module">
        const send = () => {
            const marks = Object.fromEntries(performance.getEntriesByType('mark').map(mark => [mark.name, mark.startTime]));
            const files = performance.getEntriesByType('resource');
            fetch('/measured', { method: 'POST', body: JSON.stringify({
                marks: Object.entries(marks).sort((one, other) => one[1] - other[1]).map(([name, time]) => `${name}=${Math.round(time)}`).join(' '),
                started: marks['hyperpresentation-program'] ?? 0,
                firstFrame: marks['hyperpresentation-first-frame'] ?? 0,
                lastFile: Math.max(0, ...files.map(file => file.responseEnd)),
                files: files.length,
                transferBytes: files.reduce((sum, file) => sum + file.transferSize, 0),
                decodedBytes: files.reduce((sum, file) => sum + file.decodedBodySize, 0),
            }) });
        };
        new PerformanceObserver(list => {
            if (list.getEntries().some(mark => mark.name === 'hyperpresentation-first-frame')) {
                send();
            }
        }).observe({ type: 'mark', buffered: true });
    </script>
    """;

if (args.Length < MinimumArguments || args[0] == "--help")
{
    Console.WriteLine(Usage);
    return args.Contains("--help") ? 0 : 1;
}

var browser = args[0] switch
{
    "chromium" => PageBrowser.Chromium,
    "firefox" => PageBrowser.Firefox,
    _ => throw new ArgumentException("The browser must be chromium or firefox."),
};

var root = Path.GetFullPath(args[1]);

var program = PageBrowsers.Find(browser, Environment.GetEnvironmentVariable("PATH")) ?? throw new FileNotFoundException($"No {args[0]} browser is installed.");

var loads = int.Parse(Option(args, "--loads", DefaultLoads), CultureInfo.InvariantCulture);

var seconds = int.Parse(Option(args, "--seconds", DefaultSeconds), CultureInfo.InvariantCulture);

var echo = Option(args, "--echo", string.Empty);

var page = (await File.ReadAllTextAsync(Path.Combine(root, "index.html"), CancellationToken.None)).Replace("</body>", $"{Reporter}</body>", StringComparison.Ordinal);

var (listener, address) = PageServer.Start();

Console.WriteLine("load\tlast file ms\tprogram ms\tfirst frame ms\tfiles\tsent MB\tdecoded MB\tmarks in ms");

try
{
    for (var load = 1; load <= loads; load++)
    {
        var profile = Directory.CreateTempSubdirectory("hyperpresentation-startup-").FullName;
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        using var opened = Process.Start(StartOf(browser, program, profile, address)) ?? throw new InvalidOperationException("The browser did not start.");

        // The browser's own output is read so its pipes never fill, and the page's console lines that were asked for are shown.
        opened.OutputDataReceived += static (_, _) => { };
        opened.ErrorDataReceived += (_, line) =>
        {
            if (echo.Length > 0 && line.Data is { } text && text.Contains(echo, StringComparison.Ordinal))
            {
                Console.WriteLine(text);
            }
        };
        opened.BeginOutputReadLine();
        opened.BeginErrorReadLine();
        try
        {
            Console.WriteLine($"{load}\t{Shown(await ServeUntilMeasuredAsync(listener, root, page, limit.Token))}");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"{load}\tshowed no first frame in {seconds} seconds.");
        }
        finally
        {
            opened.Kill(true);
            await opened.WaitForExitAsync(CancellationToken.None);
            Directory.Delete(profile, true);
        }
    }
}
finally
{
    listener.Stop();
}

return 0;

static string Option(string[] args, string name, string otherwise)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : otherwise;
}

static ProcessStartInfo StartOf(PageBrowser browser, string program, string profile, string address)
{
    string[] chromium =
    [
        "--headless=new",
        "--no-first-run",
        "--disable-dev-shm-usage",
        "--enable-gpu",
        "--use-angle=vulkan",
        "--ignore-gpu-blocklist",
        "--enable-unsafe-webgpu",
        "--enable-features=Vulkan",
        "--enable-logging=stderr",
        $"--user-data-dir={profile}",
        address,
    ];
    string[] firefox = ["--headless", "--no-remote", "--profile", profile, address];
    return new(program, browser == PageBrowser.Firefox ? firefox : chromium) { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true };
}

static async Task<string> ServeUntilMeasuredAsync(System.Net.HttpListener listener, string root, string page, CancellationToken cancellationToken)
{
    while (true)
    {
        var context = await listener.GetContextAsync().WaitAsync(cancellationToken);
        var path = context.Request.Url?.AbsolutePath ?? "/";
        if (path == "/measured")
        {
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var measured = await reader.ReadToEndAsync(cancellationToken);
            context.Response.Close();
            return measured;
        }

        if (path is "/" or "/index.html")
        {
            context.Response.ContentType = "text/html";
            await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(page), cancellationToken);
            context.Response.Close();
            continue;
        }

        await SendFileAsync(context, PageServer.FileOf(root, path), cancellationToken);
    }
}

static async Task SendFileAsync(System.Net.HttpListenerContext context, string? file, CancellationToken cancellationToken)
{
    if (file is null)
    {
        context.Response.StatusCode = Missing;
        context.Response.Close();
        return;
    }

    var brotli = $"{file}.br";
    var packed = File.Exists(brotli) && (context.Request.Headers["Accept-Encoding"] ?? string.Empty).Contains("br", StringComparison.Ordinal);
    context.Response.ContentType = PageServer.ContentTypeOf(file);
    if (packed)
    {
        context.Response.AddHeader("Content-Encoding", "br");
    }

    await using (var content = File.OpenRead(packed ? brotli : file))
    {
        context.Response.ContentLength64 = content.Length;
        await content.CopyToAsync(context.Response.OutputStream, cancellationToken);
    }

    context.Response.Close();
}

static string Shown(string measured)
{
    const double Million = 1_000_000;
    using var document = JsonDocument.Parse(measured);
    var read = document.RootElement;
    var lastFile = read.GetProperty("lastFile").GetDouble();
    var started = read.GetProperty("started").GetDouble();
    var firstFrame = read.GetProperty("firstFrame").GetDouble();
    var sent = read.GetProperty("transferBytes").GetDouble() / Million;
    var decoded = read.GetProperty("decodedBytes").GetDouble() / Million;
    return $"{lastFile:F0}\t{started:F0}\t{firstFrame:F0}\t{read.GetProperty("files").GetInt32()}\t{sent:F2}\t{decoded:F2}\t{read.GetProperty("marks").GetString()}";
}
