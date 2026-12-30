// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>Checks the file lock and cancellation order during browser startup. Both need a specific sequence of events.</summary>
public sealed class ChromiumSessionTests
{
    /// <summary>The first line of the address, before the browser writes the socket path.</summary>
    private const string Port = "45678";

    /// <summary>The second line of the address.</summary>
    private const string SocketPath = "/devtools/browser/test";

    /// <summary>Bounds the wait if the file never becomes readable.</summary>
    private const int ReadTimeoutSeconds = 10;

    /// <summary>Verifies that the first read can race with the browser writing its debugging address.</summary>
    /// <param name="token">Cancels the test.</param>
    /// <returns>The test run.</returns>
    [Test]
    public async Task ReadPortFile_WaitsForTheWriterToReleaseTheFile(CancellationToken token)
    {
        var profile = Directory.CreateTempSubdirectory();
        var file = Path.Combine(profile.FullName, "DevToolsActivePort");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(ReadTimeoutSeconds));
        try
        {
            await File.WriteAllTextAsync(file, $"{Port}\n{SocketPath}", deadline.Token);
            Task<string[]> reading;
            await using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                reading = ChromiumSession.ReadPortFileAsync(file, deadline.Token);
            }

            var lines = await reading;
            await Assert.That(lines[0]).IsEqualTo(Port);
            await Assert.That(lines[1]).IsEqualTo(SocketPath);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>Verifies that an incomplete address does not hold up shutdown when the browser exits.</summary>
    /// <param name="token">Cancels the test.</param>
    /// <returns>The test run.</returns>
    [Test]
    public async Task ReadPortFile_StopsWaitingWhenTheBrowserExits(CancellationToken token)
    {
        var profile = Directory.CreateTempSubdirectory();
        var file = Path.Combine(profile.FullName, "DevToolsActivePort");
        using var browser = CancellationTokenSource.CreateLinkedTokenSource(token);
        try
        {
            await File.WriteAllTextAsync(file, $"{Port}\n", token);
            var reading = ChromiumSession.ReadPortFileAsync(file, browser.Token);
            await browser.CancelAsync();
            await Assert.That(async () => await reading).Throws<OperationCanceledException>();
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }
}
