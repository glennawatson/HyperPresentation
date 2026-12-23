// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Opens the published page once in each browser a test asks for and keeps what it reported, so every check of one browser reads
/// the same run. One instance is shared by the whole test session.
/// </summary>
public sealed class PageRuns
{
    /// <summary>The seconds a browser is given to start, load the runtime and run every check.</summary>
    private const int LimitSeconds = 180;

    /// <summary>The times a profile folder's delete is tried.</summary>
    private const int DeleteTries = 20;

    /// <summary>The milliseconds between two tries to delete a profile folder.</summary>
    private const int DeleteWaitMilliseconds = 250;

    /// <summary>The address of a page with nothing in it.</summary>
    private const string EmptyPage = "about:blank";

    /// <summary>The runs so far, by browser. Each is started once.</summary>
    private readonly ConcurrentDictionary<PageBrowser, Lazy<Task<PageRunResult>>> _runs = new();

    /// <summary>Gets what the page reported in a browser, opening it there if no test has yet.</summary>
    /// <param name="browser">The browser.</param>
    /// <returns>The report, or why there is none.</returns>
    public Task<PageRunResult> ReportOfAsync(PageBrowser browser) =>
        _runs.GetOrAdd(browser, static key => new(() => RunAsync(key))).Value;

    /// <summary>Gets a folder the build recorded in the assembly.</summary>
    /// <param name="key">The record's name.</param>
    /// <returns>The folder.</returns>
    private static string Recorded(string key) =>
        typeof(PageRuns).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(data => data.Key == key).Value!;

    /// <summary>Gets the folder that holds the projects' folders, which the JavaScript modules are found in.</summary>
    /// <returns>The folder.</returns>
    private static string SourceRoot() => Path.GetFullPath(Recorded("SourceRoot"));

    /// <summary>Opens the page in a browser and waits for its report.</summary>
    /// <param name="browser">The browser.</param>
    /// <returns>The report, or why there is none.</returns>
    /// <exception cref="InvalidOperationException">The browser's program did not start.</exception>
    private static async Task<PageRunResult> RunAsync(PageBrowser browser)
    {
        var root = Recorded("BrowserRunRoot");
        if (PageBrowsers.Find(browser, Environment.GetEnvironmentVariable("PATH")) is not { } program)
        {
            return new(null, $"No {browser} is installed. Looked on the search path, and where its system installs it, for: {string.Join(", ", PageBrowsers.NamesOf(browser))}.");
        }

        var served = Path.GetFullPath(root);
        var profile = Directory.CreateTempSubdirectory("hyperpresentation-page-").FullName;
        if (browser == PageBrowser.Firefox)
        {
            await File.WriteAllTextAsync(Path.Combine(profile, PageBrowsers.FirefoxPreferencesFile), PageBrowsers.FirefoxPreferences, CancellationToken.None).ConfigureAwait(false);
        }

        var (listener, address) = PageServer.Start();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(LimitSeconds));

        // Chromium starts on an empty page and is sent to the real one once it counts what the page runs.
        var counted = browser == PageBrowser.Chromium;
        var page = $"{address}index.html";
        using var process = Process.Start(PageBrowsers.StartOf(browser, program, profile, counted ? EmptyPage : page))
            ?? throw new InvalidOperationException($"{program} did not start.");

        // The browser's own chatter is read and dropped, so it never waits on a full pipe.
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        try
        {
            if (!counted)
            {
                return new(await PageServer.ServeUntilReportedAsync(listener, served, limit.Token).ConfigureAwait(false), null);
            }

            var session = await ChromiumSession.ConnectAsync(profile, limit.Token).ConfigureAwait(false);
            await using (session.ConfigureAwait(false))
            {
                await session.CountAndOpenAsync(page, limit.Token).ConfigureAwait(false);
                var report = await PageServer.ServeUntilReportedAsync(listener, served, limit.Token).ConfigureAwait(false);
                await ScriptCoverageReport.SaveAsync(await session.TakeCountsAsync(limit.Token).ConfigureAwait(false), SourceRoot(), limit.Token).ConfigureAwait(false);
                return new(report, null);
            }
        }
        catch (OperationCanceledException)
        {
            // A report with no line for any check fails every check of this browser, each with this as what was reported.
            return new($"The page in {browser} sent no report within {LimitSeconds} seconds.", null);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            _ = await errors.ConfigureAwait(false);
            _ = await output.ConfigureAwait(false);
            listener.Close();
            await DeleteProfileAsync(profile).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Deletes a browser's profile folder. Windows keeps a file locked for a moment after the program that held it has gone, so the
    /// delete is tried again. A folder that still cannot be deleted is left: it is in the temporary folder, which the system clears.
    /// </summary>
    /// <param name="profile">The profile folder.</param>
    /// <returns>A task that completes when the folder is deleted or the tries are used up.</returns>
    private static async Task DeleteProfileAsync(string profile)
    {
        using var tries = new PeriodicTimer(TimeSpan.FromMilliseconds(DeleteWaitMilliseconds));
        for (var attempt = 0; attempt < DeleteTries; attempt++)
        {
            try
            {
                Directory.Delete(profile, recursive: true);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _ = await tries.WaitForNextTickAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }
    }
}
