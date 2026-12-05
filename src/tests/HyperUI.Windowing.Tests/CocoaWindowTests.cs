// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperUI.Windowing.Tests;

/// <summary>
/// Opens a real Cocoa window. AppKit only works on a process's main thread, which a test does not have, so the test starts the
/// window run program and reads what it reports. The test skips on other operating systems.
/// </summary>
public sealed class CocoaWindowTests
{
    /// <summary>The longest the window run may take, in seconds.</summary>
    private const double TimeoutSeconds = 120;

    /// <summary>A Cocoa window opens and copies to the pasteboard.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowOpensAndCopiesToThePasteboard(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Cocoa windows only run on macOS.");
            return;
        }

        var report = await RunAsync(cancellationToken);

        await Assert.That(report).Contains("clipboard: ok");
        await Assert.That(report).Contains("result: ok");
    }

    /// <summary>Starts the window run program and waits for it to end.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>What the program wrote, ending with its verdict when it ran to the end.</returns>
    /// <exception cref="InvalidOperationException">The program could not be started.</exception>
    private static async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var program = Path.Combine(AppContext.BaseDirectory, "HyperUI.CocoaWindowRun.dll");
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(program);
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
}
