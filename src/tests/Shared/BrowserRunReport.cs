// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Testing;

/// <summary>
/// What the checks that run inside a browser page found, as the text the page sends back: one line for each check, <c>PASS name</c>,
/// <c>FAIL name: reason</c>, or <c>NONE name: reason</c> for a check the browser has not got what it takes to run. The page's program writes it and the tests that opened the browser read it.
/// </summary>
internal sealed class BrowserRunReport
{
    /// <summary>What a line of a check that passed starts with.</summary>
    private const string Pass = "PASS ";

    /// <summary>What a line of a check that failed starts with.</summary>
    private const string Fail = "FAIL ";

    /// <summary>What a line of a check the browser cannot run starts with.</summary>
    private const string None = "NONE ";

    /// <summary>The lines so far.</summary>
    private readonly StringBuilder _lines = new();

    /// <summary>
    /// Gets what is told the name of each check as it starts, or <see langword="null"/> to tell nobody. The page tells the test
    /// that opened it, so a run that stops says which check it stopped in.
    /// </summary>
    internal Action<string>? Starting { get; init; }

    /// <inheritdoc/>
    public override string ToString() => _lines.ToString();

    /// <summary>Finds what a report says of one check.</summary>
    /// <param name="report">The report's text.</param>
    /// <param name="check">The check's name.</param>
    /// <returns>Empty when the check passed, its reason when it failed, and a note that it is missing when the report has no line for it.</returns>
    internal static string FailureOf(string report, string check)
    {
        var passed = $"{Pass}{check}";
        var failed = $"{Fail}{check}:";
        foreach (var line in report.AsSpan().EnumerateLines())
        {
            if (line.SequenceEqual(passed))
            {
                return string.Empty;
            }

            if (line.StartsWith(failed, StringComparison.Ordinal))
            {
                return line[failed.Length..].Trim().ToString();
            }
        }

        return $"The page reported nothing for \"{check}\". It reported: {report}";
    }

    /// <summary>Finds why a report says a check could not be run in its browser.</summary>
    /// <param name="report">The report's text.</param>
    /// <param name="check">The check's name.</param>
    /// <returns>The reason, or <see langword="null"/> when the check was run.</returns>
    internal static string? MissingOf(string report, string check)
    {
        var missing = $"{None}{check}:";
        foreach (var line in report.AsSpan().EnumerateLines())
        {
            if (line.StartsWith(missing, StringComparison.Ordinal))
            {
                return line[missing.Length..].Trim().ToString();
            }
        }

        return null;
    }

    /// <summary>Writes the line of a check the browser has not got what it takes to run.</summary>
    /// <param name="name">The check's name.</param>
    /// <param name="reason">What the browser lacks.</param>
    internal void Missing(string name, string reason)
    {
        Starting?.Invoke(name);
        _ = _lines.Append(None).Append(name).Append(": ").Append(reason).Append('\n');
    }

    /// <summary>Runs one check and writes its line.</summary>
    /// <param name="name">The check's name.</param>
    /// <param name="check">The check, which throws when it fails.</param>
    /// <returns>A task that completes when the check has run.</returns>
    internal async Task RunAsync(string name, Func<Task> check)
    {
        Starting?.Invoke(name);
        try
        {
            await check();
            _ = _lines.Append(Pass).Append(name).Append('\n');
        }
        catch (Exception error)
        {
            // One line for each check, so the reason's own line breaks are taken out.
            var reason = $"{error.GetType().Name}: {error.Message} {error.StackTrace}".ReplaceLineEndings(" ");
            _ = _lines.Append(Fail).Append(name).Append(": ").Append(reason).Append('\n');
        }
    }
}
