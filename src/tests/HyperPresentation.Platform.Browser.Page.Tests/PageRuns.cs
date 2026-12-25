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
    /// <summary>
    /// The longest, in minutes, a browser may show no sign of life: no file asked for and no check started. A page on a busy
    /// machine runs slowly but is never silent this long, and one that has stopped is.
    /// </summary>
    private const int SilenceMinutes = 3;

    /// <summary>The longest, in minutes, a whole run may take, which stops a page that keeps busy and never reports.</summary>
    private const int WholeMinutes = 20;

    /// <summary>The times a profile folder's delete is tried.</summary>
    private const int DeleteTries = 20;

    /// <summary>The milliseconds between two tries to delete a profile folder.</summary>
    private const int DeleteWaitMilliseconds = 250;

    /// <summary>The address of a page with nothing in it.</summary>
    private const string EmptyPage = "about:blank";

    /// <summary>The folder in a browser's profile for the files the page asks to be chosen.</summary>
    private const string ChosenFilesFolder = "hyperpresentation-chosen-files";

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
        using var watch = new PageWatch(TimeSpan.FromMinutes(SilenceMinutes), TimeSpan.FromMinutes(WholeMinutes));

        // Chromium starts on an empty page and is sent to the real one once the test can reach it, to count what the page runs
        // and to make a person's input for it.
        var counted = browser != PageBrowser.Firefox;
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
                return new(await PageServer.ServeUntilReportedAsync(listener, served, null, watch).ConfigureAwait(false), null);
            }

            if (await ConnectUnlessEndedAsync(process, profile, watch.Token).ConfigureAwait(false) is not { } session)
            {
                // A machine with no display gives a browser no window, which is not a fault of the page. With no window asked for,
                // the browser ending is a failure, reported for every check.
                var said = $"{browser} ended before the page opened: {LastLineOf(await errors.ConfigureAwait(false))}";
                return browser == PageBrowser.ChromiumWindow ? new(null, said) : new(said, null);
            }

            await using (session.ConfigureAwait(false))
            {
                var files = Path.Combine(profile, ChosenFilesFolder);
                watch.Heard("the browser's debugging port opened");
                return new(await ServeChromiumAsync(session, new(listener, page, served, files), browser == PageBrowser.Chromium, watch).ConfigureAwait(false), null);
            }
        }
        catch (OperationCanceledException)
        {
            // A report with no line for any check fails every check of this browser, each with this as what was reported: why the
            // wait ended and how far the page had come, so a run that stops says where.
            return new(watch.WhyEnded(browser), null);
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

    /// <summary>Gets the last line a browser wrote that has anything on it, which is where it says why it ended.</summary>
    /// <param name="written">What the browser wrote.</param>
    /// <returns>The line, or a note that it wrote nothing.</returns>
    private static string LastLineOf(string written)
    {
        var lines = written.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return lines.Length == 0 ? "it said nothing." : lines[^1];
    }

    /// <summary>Sends a Chromium to the page, makes the input the page asks for, and waits for its report.</summary>
    /// <param name="session">The session with the browser.</param>
    /// <param name="served">The page and where its files are.</param>
    /// <param name="counts">Whether what the page ran of the JavaScript modules is written as a coverage report.</param>
    /// <param name="watch">Is told each sign of life of the page, and ends the wait when the page is silent too long.</param>
    /// <returns>The report.</returns>
    private static async Task<string> ServeChromiumAsync(ChromiumSession session, ServedPage served, bool counts, PageWatch watch)
    {
        var cancellationToken = watch.Token;
        var input = new ChromiumRealInput(session, served.ChosenFiles);
        await session.CountAndOpenAsync(served.Address, cancellationToken).ConfigureAwait(false);
        var report = await PageServer.ServeUntilReportedAsync(served.Listener, served.Root, input.DoAsync, watch).ConfigureAwait(false);
        if (counts)
        {
            watch.Heard("the report arrived");
            await ScriptCoverageReport.SaveAsync(await session.TakeCountsAsync(cancellationToken).ConfigureAwait(false), SourceRoot(), cancellationToken).ConfigureAwait(false);
        }

        return report;
    }

    /// <summary>Reaches a Chromium that is starting, unless it ends first.</summary>
    /// <param name="process">The browser.</param>
    /// <param name="profile">The browser's profile folder.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The session, or <see langword="null"/> when the browser ended before it could be reached.</returns>
    private static async Task<ChromiumSession?> ConnectUnlessEndedAsync(Process process, string profile, CancellationToken cancellationToken)
    {
        using var settled = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var connecting = ChromiumSession.ConnectAsync(profile, settled.Token);
        var ending = process.WaitForExitAsync(settled.Token);
        var first = await Task.WhenAny(connecting, ending).ConfigureAwait(false);
        await settled.CancelAsync().ConfigureAwait(false);
        if (first == connecting)
        {
            await ending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return await connecting.ConfigureAwait(false);
        }

        await ((Task)connecting).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        cancellationToken.ThrowIfCancellationRequested();
        return null;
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
