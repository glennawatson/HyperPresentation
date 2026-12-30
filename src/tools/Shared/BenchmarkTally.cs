// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Scripts;

/// <summary>Keeps what a benchmark page has told its runner: what it is measuring, each result, and how it ended.</summary>
/// <param name="partial">The file each result is added to as it arrives, so a run that is stopped still leaves what it measured.</param>
/// <param name="shown">Writes a result as the line a person reads.</param>
internal sealed class BenchmarkTally(string partial, Func<string, string> shown)
{
    /// <summary>Gets the results so far, each as the page sent it.</summary>
    internal List<string> Results { get; } = [];

    /// <summary>Gets what the page said when it finished, or the JSON for nothing while it has not.</summary>
    internal string Finished { get; private set; } = "null";

    /// <summary>Gets why the run failed, or an empty text while it has not.</summary>
    internal string Failure { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether the page has more to tell.</summary>
    internal bool IsRunning => Finished == "null" && Failure.Length == 0;

    /// <summary>Gets what the page last said it was about to measure.</summary>
    internal string Measuring { get; private set; } = string.Empty;

    /// <summary>Takes one thing the page posted.</summary>
    /// <param name="path">Where the page posted it, which says what it is.</param>
    /// <param name="body">What the page posted.</param>
    /// <returns>A task that completes when it is kept.</returns>
    internal async Task TakeAsync(string path, string body)
    {
        switch (path)
        {
            case "/started":
            {
                Console.WriteLine($"Started: {body}");
                break;
            }

            case "/starting":
            {
                Measuring = body;
                break;
            }

            case "/result":
            {
                Results.Add(body);
                await File.AppendAllTextAsync(partial, $"{body}\n", CancellationToken.None);
                Console.WriteLine(shown(body));
                break;
            }

            case "/finished":
            {
                Finished = body;
                break;
            }

            default:
            {
                Failure = $"{path}: {body}";
                break;
            }
        }
    }

    /// <summary>Notes that the page did not finish in the time it was given, with how far it had come.</summary>
    internal void RanOutOfTime() =>
        Failure = $"The page did not finish in the time allowed. It had {Results.Count} results and was measuring: {(Measuring.Length == 0 ? "nothing yet" : Measuring)}.";
}
