#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property IsAotCompatible=false
#:property PublishAot=false
#:include Shared/ScriptProcess.cs
#:include Shared/BenchmarkTally.cs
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
using System.Text.Encodings.Web;
using System.Text.Json;
using HyperPresentation.Platform.Browser.Page.Tests;
using HyperPresentation.Scripts;

// Publishes the page that measures benchmarks in a browser, opens it in a browser with no window, and collects what it measured.
// BenchmarkDotNet cannot run in WebAssembly, so the page times the same benchmark methods itself and sends each result here.
const string Usage =
    "dotnet run --file src/tools/RunBrowserBenchmarks.cs -- <chromium|firefox> [--filter text] [--rounds n] [--warmup n] [--milliseconds n] [--minutes n] [--software] [--no-publish] [--coreclr]";

const string Project = "benchmarks/HyperPresentation.Browser.Benchmarks/HyperPresentation.Browser.Benchmarks.csproj";

// The page is published for the browser platform on Mono, the default, and for plain .NET 11 on CoreCLR; see BrowserRuntime.props.
const string PublishedOnMono = "benchmarks/HyperPresentation.Browser.Benchmarks/bin/Release/net11.0-browser/publish/wwwroot";

const string PublishedOnCoreClr = "benchmarks/HyperPresentation.Browser.Benchmarks/bin/Release/net11.0/publish/wwwroot";

const string DefaultMinutes = "15";

const int PublishMinutes = 20;

const int Missing = 404;

const double Million = 1_000_000;

if (args.Length == 0 || args[0] == "--help")
{
    Console.WriteLine(Usage);
    return args.Length == 0 ? 1 : 0;
}

var browser = args[0] switch
{
    "chromium" => PageBrowser.Chromium,
    "firefox" => PageBrowser.Firefox,
    _ => throw new ArgumentException("The browser must be chromium or firefox."),
};

var software = args.Contains("--software");

var coreClr = args.Contains("--coreclr");

var source = Directory.Exists(Path.Combine(ScriptProcess.Root(), "src")) ? Path.Combine(ScriptProcess.Root(), "src") : ScriptProcess.Root();

var program = PageBrowsers.Find(browser, Environment.GetEnvironmentVariable("PATH")) ?? throw new FileNotFoundException($"No {args[0]} browser is installed.");

if (!args.Contains("--no-publish"))
{
    using var publishing = new CancellationTokenSource(TimeSpan.FromMinutes(PublishMinutes));
    var status = await ScriptProcess.RunAsync(
        ScriptProcess.Dotnet,
        ["publish", Project, "-c", "Release", "-v", "q", "-nologo", $"-p:HyperPresentationBrowserRuntime={(coreClr ? "CoreClr" : "Mono")}"],
        source,
        publishing.Token);
    if (status != 0)
    {
        return status;
    }
}

var root = Path.GetFullPath(Path.Combine(source, coreClr ? PublishedOnCoreClr : PublishedOnMono));

var (raw, compressed, files) = SizeOf(root);

Console.WriteLine($"Download: {files} files, {raw / Million:F2} MB as built, {compressed / Million:F2} MB with Brotli.");

var query = new StringBuilder("?filter=").Append(Uri.EscapeDataString(Option(args, "--filter", string.Empty)));

foreach (var name in (string[])["rounds", "warmup", "milliseconds"])
{
    if (Option(args, $"--{name}", string.Empty) is { Length: > 0 } value)
    {
        _ = query.Append('&').Append(name).Append('=').Append(Uri.EscapeDataString(value));
    }
}

var (listener, address) = PageServer.Start();

var profile = Directory.CreateTempSubdirectory("hyperpresentation-benchmarks-").FullName;

using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(int.Parse(Option(args, "--minutes", DefaultMinutes), CultureInfo.InvariantCulture)));

using var page = Process.Start(StartOf(browser, program, profile, $"{address}{query}", software)) ?? throw new InvalidOperationException("The browser did not start.");

var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "hyperpresentation", "browser-benchmarks");

_ = Directory.CreateDirectory(folder);

var partial = Path.Combine(folder, $"{args[0]}-results-as-they-arrive.jsonl");

File.Delete(partial);

var tally = new BenchmarkTally(partial, Shown);

try
{
    while (tally.IsRunning)
    {
        var context = await listener.GetContextAsync().WaitAsync(limit.Token);
        var path = context.Request.Url?.AbsolutePath ?? "/";
        if (context.Request.HttpMethod == "POST")
        {
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(limit.Token);
            context.Response.Close();
            await tally.TakeAsync(path, body);
            continue;
        }

        var file = PageServer.FileOf(root, path == "/" ? "/index.html" : path);
        if (file is null)
        {
            context.Response.StatusCode = Missing;
            context.Response.Close();
            continue;
        }

        context.Response.ContentType = PageServer.ContentTypeOf(file);
        await using (var content = File.OpenRead(file))
        {
            context.Response.ContentLength64 = content.Length;
            await content.CopyToAsync(context.Response.OutputStream, limit.Token);
        }

        context.Response.Close();
    }
}
catch (OperationCanceledException)
{
    tally.RanOutOfTime();
}
finally
{
    page.Kill(true);
    await page.WaitForExitAsync(CancellationToken.None);
    listener.Stop();
    Directory.Delete(profile, true);
}

var report = Path.Combine(folder, $"{args[0]}{(software ? "-software" : string.Empty)}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");

var written = new StringBuilder("{\"browser\":\"").Append(args[0])
    .Append("\",\"softwareGpu\":").Append(software ? "true" : "false")
    .Append(",\"downloadBytes\":").Append(raw)
    .Append(",\"downloadBrotliBytes\":").Append(compressed)
    .Append(",\"failure\":\"").Append(JavaScriptEncoder.Default.Encode(tally.Failure))
    .Append("\",\"finished\":").Append(tally.Finished)
    .Append(",\"results\":[").AppendJoin(',', tally.Results).Append("]}");

await File.WriteAllTextAsync(report, written.ToString(), CancellationToken.None);

Console.WriteLine($"Finished: {tally.Finished}");

Console.WriteLine($"Report: {report}");

if (tally.Failure.Length > 0)
{
    await Console.Error.WriteLineAsync(tally.Failure);
    return 1;
}

return 0;

static string Option(string[] args, string name, string otherwise)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : otherwise;
}

// A benchmark is measured on the machine's own GPU unless the software one is asked for, which is what a CI runner has.
static ProcessStartInfo StartOf(PageBrowser browser, string program, string profile, string address, bool software)
{
    if (browser == PageBrowser.Firefox)
    {
        return new(program, ["--headless", "--no-remote", "--profile", profile, address]) { UseShellExecute = false };
    }

    string[] gpu = software
        ? ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--use-webgpu-adapter=swiftshader"]
        : ["--enable-gpu", "--use-angle=vulkan"];
    string[] arguments =
    [
        "--headless=new",
        "--no-first-run",
        "--disable-dev-shm-usage",
        "--ignore-gpu-blocklist",
        "--enable-unsafe-webgpu",
        "--enable-features=Vulkan",
        "--enable-precise-memory-info",
        .. gpu,
        $"--user-data-dir={profile}",
        address,
    ];
    return new(program, arguments) { UseShellExecute = false };
}

// What a browser downloads: every file as built, and each as its Brotli copy where the build made one.
static (long Raw, long Compressed, int Files) SizeOf(string root)
{
    var raw = 0L;
    var compressed = 0L;
    var files = 0;
    foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
    {
        if (file.EndsWith(".br", StringComparison.Ordinal) || file.EndsWith(".gz", StringComparison.Ordinal))
        {
            continue;
        }

        var length = new FileInfo(file).Length;
        var brotli = $"{file}.br";
        files++;
        raw += length;
        compressed += File.Exists(brotli) ? new FileInfo(brotli).Length : length;
    }

    return (raw, compressed, files);
}

static string Shown(string result)
{
    const int NameWidth = -78;
    const int NumberWidth = 12;
    using var document = JsonDocument.Parse(result);
    var read = document.RootElement;
    var name = $"{read.GetProperty("name").GetString()} [{read.GetProperty("parameters").GetString()}]";
    var mean = Time(read.GetProperty("meanNanoseconds").GetDouble());
    var error = Time(read.GetProperty("errorNanoseconds").GetDouble());
    var problem = read.GetProperty("problem").GetString();
    if (read.GetProperty("rounds").GetInt32() == 0)
    {
        return $"{name,NameWidth} not measured: {problem}";
    }

    var allocated = read.GetProperty("allocatedBytes").GetDouble();
    var first = Time(read.GetProperty("firstCallNanoseconds").GetDouble());
    return $"{name,NameWidth} {mean,NumberWidth} ± {error,-NumberWidth} {allocated,NumberWidth:N0} B  first call {first} {problem}";
}

static string Time(double nanoseconds)
{
    const double Thousand = 1000;
    return nanoseconds switch
    {
        >= Million => $"{nanoseconds / Million:F3} ms",
        >= Thousand => $"{nanoseconds / Thousand:F3} us",
        _ => $"{nanoseconds:F2} ns",
    };
}
