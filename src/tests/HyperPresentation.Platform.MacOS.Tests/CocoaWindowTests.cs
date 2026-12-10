// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// Opens a real Cocoa window. AppKit only works on a process's main thread, which a test does not have, so the test starts the
/// window run app and reads what it reports.
/// </summary>
public sealed partial class CocoaWindowTests
{
    /// <summary>The longest the window run may take, in seconds.</summary>
    private const double TimeoutSeconds = 120;

    /// <summary>A Cocoa window opens and copies to the pasteboard.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowOpensAndCopiesToThePasteboard(CancellationToken cancellationToken)
    {
        var report = await RunAsync(string.Empty, cancellationToken);

        await Assert.That(report).Contains("clipboard: ok");
        await Assert.That(report).Contains("result: ok");
    }

    /// <summary>Every step of the window run worked: the window, input, menus, accessibility, drawing and closing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task EveryWindowStepWorks(CancellationToken cancellationToken)
    {
        var report = await RunAsync(string.Empty, cancellationToken);

        await Assert.That(report).DoesNotContain(": failed");
        await Assert.That(report).Contains("pointer: ok");
        await Assert.That(report).Contains("keyboard: ok");
        await Assert.That(report).Contains("menu entries: ok");
        await Assert.That(report).Contains("accessibility publish: ok");
        await Assert.That(report).Contains("frames: ok");
        await Assert.That(report).Contains("user close: ok");
        await Assert.That(report).Contains("after dispose: ok");
    }

    /// <summary>Alerts and file panels show, and are ended by the run program as a click would end them.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task DialogsShowAndEnd(CancellationToken cancellationToken)
    {
        var report = await RunAsync("dialogs", cancellationToken);

        await Assert.That(report).Contains("alerts: ok");
        await Assert.That(report).Contains("result: ok");
    }

    /// <summary>Starts the window run program and waits for it to end.</summary>
    /// <param name="argument">The program's argument, or empty for none.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>What the program wrote, ending with its verdict when it ran to the end.</returns>
    /// <exception cref="InvalidOperationException">The program could not be started.</exception>
    private static async Task<string> RunAsync(string argument, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(WindowRunPath()) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (argument.Length > 0)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The window run program did not start.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            // A window run that hangs is ended, which closes its output, so the test can report what it wrote up to then.
            process.Kill(true);
        }

        return $"{await output}{await errors}";
    }

    /// <summary>Gets the path of the window run app's program, inside its app bundle, which the build records in this assembly.</summary>
    /// <returns>The path.</returns>
    /// <exception cref="InvalidOperationException">The build recorded no path.</exception>
    private static string WindowRunPath() =>
        typeof(CocoaWindowTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(static attribute => attribute.Key == "CocoaWindowRun")?.Value
        ?? throw new InvalidOperationException("The build recorded no path for the window run app.");
}
