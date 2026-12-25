// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Watches a page for signs of life, and ends the wait for its report when there are none. A page on a busy machine runs slowly
/// but keeps asking for files and starting checks, so the wait is limited by how long the page is silent and not by how long the
/// whole run takes. A run that never ends is still stopped, by a much longer limit on the whole.
/// </summary>
/// <param name="silence">The longest the page may be silent.</param>
/// <param name="whole">The longest the whole run may take.</param>
[DebuggerDisplay("PageWatch: {Started.Count} checks started, last heard of {LastHeard}")]
internal sealed class PageWatch(TimeSpan silence, TimeSpan whole) : IDisposable
{
    /// <summary>Ends the wait when the page has been silent too long.</summary>
    private readonly CancellationTokenSource _silent = new(silence);

    /// <summary>Ends the wait when the whole run has taken too long.</summary>
    private readonly CancellationTokenSource _whole = new(whole);

    /// <summary>Times the run.</summary>
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>The token that ends the wait, made once.</summary>
    private CancellationTokenSource? _either;

    /// <summary>Gets the token that ends the wait for the page.</summary>
    internal CancellationToken Token => (_either ??= CancellationTokenSource.CreateLinkedTokenSource(_silent.Token, _whole.Token)).Token;

    /// <summary>Gets the checks the page said it started, in order, each with the seconds into the run it started at.</summary>
    internal List<(string Check, double Seconds)> Started { get; } = [];

    /// <summary>Gets what the page last did that the test heard of.</summary>
    internal string LastHeard { get; private set; } = "nothing";

    /// <summary>Gets a value indicating whether the wait ended because the whole run took too long, and not because the page fell silent.</summary>
    internal bool RanTooLong => _whole.IsCancellationRequested;

    /// <inheritdoc/>
    public void Dispose()
    {
        _either?.Dispose();
        _silent.Dispose();
        _whole.Dispose();
    }

    /// <summary>Notes a sign of life, which gives the page its full time of silence again.</summary>
    /// <param name="what">What the page did.</param>
    internal void Heard(string what)
    {
        LastHeard = $"{what} at {_clock.Elapsed.TotalSeconds:0.0} s";

        // A watch whose time already ran out stays ended.
        if (!_silent.IsCancellationRequested)
        {
            _silent.CancelAfter(silence);
        }
    }

    /// <summary>Notes that the page started a check.</summary>
    /// <param name="check">The check's name.</param>
    internal void StartedCheck(string check)
    {
        Started.Add((check, _clock.Elapsed.TotalSeconds));
        Heard($"started \"{check}\"");
    }

    /// <summary>Says why the wait ended and how far the page had come, for the failure of every check of the run.</summary>
    /// <param name="browser">The browser.</param>
    /// <returns>The reason.</returns>
    internal string WhyEnded(PageBrowser browser)
    {
        var limit = RanTooLong
            ? $"the run took longer than {whole.TotalSeconds:0} seconds"
            : $"nothing was heard from it for {silence.TotalSeconds:0} seconds";
        var checks = Started.Count == 0
            ? "It had started no check."
            : $"It had started {Started.Count} checks: {string.Join(", ", Started.Select(static started => $"{started.Check} ({started.Seconds:0.0} s)"))}.";
        return $"The page in {browser} sent no report: {limit}. The last heard of it was {LastHeard}. {checks}";
    }
}
