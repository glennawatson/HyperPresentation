// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if APPKIT_TEST_HOST
using Microsoft.Testing.Platform.Builder;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Runs the testing platform beside AppKit's loop and exits the process with its exit code.</summary>
internal static class MacTestRunner
{
    /// <summary>The exit code when the test run could not start.</summary>
    private const int RunFailed = 1;

    /// <summary>Runs the tests in this process and exits with the testing platform's exit code.</summary>
    /// <returns>A task that never completes normally, since the process exits.</returns>
    internal static async Task RunAsync()
    {
        try
        {
            var arguments = Environment.GetCommandLineArgs() is [_, .. var rest] ? rest : [];
            var builder = await TestApplication.CreateBuilderAsync(arguments).ConfigureAwait(false);
            builder.AddSelfRegisteredExtensions(arguments);
            using var application = await builder.BuildAsync().ConfigureAwait(false);
            Environment.Exit(await application.RunAsync().ConfigureAwait(false));
        }
        catch (Exception exception)
        {
            // The run loop keeps the process alive, so a failure must still exit or the run waits until it times out.
            await Console.Error.WriteLineAsync($"The test run failed to start: {exception}").ConfigureAwait(false);
            Environment.Exit(RunFailed);
        }
    }
}
#endif
