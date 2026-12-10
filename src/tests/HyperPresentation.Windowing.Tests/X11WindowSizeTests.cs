// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window opens at the size the reader had it when it was last closed.</summary>
[NotInParallel]
public sealed class X11WindowSizeTests
{
    /// <summary>The longest the test waits for the server, in seconds.</summary>
    private const double TimeoutSeconds = 20;

    /// <summary>The longest one wait for window events lasts, in milliseconds.</summary>
    private const int PumpMilliseconds = 50;

    /// <summary>The width asked for, in logical units.</summary>
    private const int WantedWidth = 700;

    /// <summary>The height asked for, in logical units.</summary>
    private const int WantedHeight = 500;

    /// <summary>A window asked for a size takes it, once the server reports the change back.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowTakesTheSizeItIsAskedFor()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return;
        }

        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, name);
        window.Show();
        window.SetSize(WantedWidth, WantedHeight);

        // The server answers with a configure event, which the window takes while it pumps its events.
        var deadline = Stopwatch.GetTimestamp() + (long)(Stopwatch.Frequency * TimeoutSeconds);
        while (window.ClientSize.Width != (int)Math.Round(WantedWidth * window.Scale) && Stopwatch.GetTimestamp() < deadline)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        await Assert.That((int)Math.Round(window.ClientSize.Width / window.Scale)).IsEqualTo(WantedWidth);
        await Assert.That((int)Math.Round(window.ClientSize.Height / window.Scale)).IsEqualTo(WantedHeight);
    }
}
