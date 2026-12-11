// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if APPKIT_TEST_HOST
using Microsoft.Testing.Platform.Builder;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Runs the testing platform inside the AppKit test app and exits the process with its exit code.</summary>
internal static class MacTestRunner
{
    /// <summary>The exit code when the test run could not start.</summary>
    private const int RunFailed = 1;

    /// <summary>The file descriptor of standard output.</summary>
    private const int StandardOutput = 1;

    /// <summary>Writes where this process runs from and what the coverage collector gave it, to find why its coverage is empty.</summary>
    /// <param name="output">The app's output.</param>
    /// <param name="arguments">The command line.</param>
    private static void WriteCoverageDiagnostics(TextWriter output, string[] arguments)
    {
        output.WriteLine($"COVDIAG pid={Environment.ProcessId} path={Environment.ProcessPath} base={AppContext.BaseDirectory} args={string.Join(' ', arguments)}");
        foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory, "HyperPresentation*.dll", SearchOption.AllDirectories))
        {
            output.WriteLine($"COVDIAG dll={file} bytes={new FileInfo(file).Length}");
        }

        foreach (System.Collections.DictionaryEntry variable in Environment.GetEnvironmentVariables())
        {
            var name = (string)variable.Key;
            if (name.Contains("COV", StringComparison.OrdinalIgnoreCase) || name.StartsWith("TESTINGPLATFORM", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("DOTNET", StringComparison.OrdinalIgnoreCase) || name.StartsWith("CORECLR", StringComparison.OrdinalIgnoreCase))
            {
                output.WriteLine($"COVDIAG env {name}={variable.Value}");
            }
        }
    }

    /// <summary>Runs the tests in this process and exits with the testing platform's exit code.</summary>
    /// <returns>A task that never completes normally, since the process exits.</returns>
    internal static async Task RunAsync()
    {
        // An app bundle sends Console to the system log, so the launcher reads the real standard output instead.
        var standardOutput = new StreamWriter(new FileStream(new SafeFileHandle(StandardOutput, false), FileAccess.Write)) { AutoFlush = true };
        await using (standardOutput.ConfigureAwait(false))
        {
            var reporter = new MacTestOutputReporter(standardOutput);
            try
            {
                var arguments = Environment.GetCommandLineArgs() is [_, .. var rest] ? rest : [];
                WriteCoverageDiagnostics(standardOutput, arguments);
                var builder = await TestApplication.CreateBuilderAsync(arguments).ConfigureAwait(false);
                builder.AddSelfRegisteredExtensions(arguments);
                builder.TestHost.AddDataConsumer(_ => reporter);
                using var application = await builder.BuildAsync().ConfigureAwait(false);
                var exitCode = await application.RunAsync().ConfigureAwait(false);
                reporter.WriteTotals();
                Environment.Exit(exitCode);
            }
            catch (Exception exception)
            {
                // The app's run loop keeps the process alive, so a failure must still exit or the launcher waits until it times out.
                reporter.WriteError($"The test run failed to start: {exception}");
                Environment.Exit(RunFailed);
            }
        }
    }
}
#endif
