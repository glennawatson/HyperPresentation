// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text.RegularExpressions;

namespace HyperPresentation.Icons.Tests;

/// <summary>Runs the <c>dotnet</c> command, as a build of a project that references the packages does.</summary>
internal static partial class DotNetCommand
{
    /// <summary>The longest a command runs before it is cancelled.</summary>
    private static readonly TimeSpan LongestRun = TimeSpan.FromMinutes(20);

    /// <summary>Runs a command and waits for it to end.</summary>
    /// <param name="folder">The folder it runs in.</param>
    /// <param name="arguments">The command's arguments.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>How it ended.</returns>
    internal static async Task<CommandResult> RunAsync(string folder, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(LongestRun);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var errors = process.StandardError.ReadToEndAsync(timeout.Token);
        await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);

        // The build and pack commands print every error they fail with, so the text says whether they succeeded.
        var text = await output.ConfigureAwait(false) + await errors.ConfigureAwait(false);
        return new(!Failure().IsMatch(text), text);
    }

    /// <summary>Finds the text of a command that failed: an error with a code, or a build that says it failed.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"\berror [A-Za-z]+\d+:|Build FAILED|Unhandled exception", RegexOptions.IgnoreCase)]
    private static partial Regex Failure();
}
