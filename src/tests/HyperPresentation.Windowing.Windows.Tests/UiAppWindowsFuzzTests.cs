// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.App;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Platform;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Runs generated apps in real Win32 windows and closes each window as the user would. Skips without Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class UiAppWindowsFuzzTests
{
    /// <summary>The class every HyperPresentation window has.</summary>
    private const string ClassName = "HyperPresentationWindow";

    /// <summary>The message the close button sends.</summary>
    private const uint CloseMessage = 0x0010;

    /// <summary>The largest side of a window.</summary>
    private const int LargestSide = 200;

    /// <summary>The longest text added to a title or given as an id.</summary>
    private const int LongestText = 24;

    /// <summary>The longest a window is waited for.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(30);

    /// <summary>How often the window is looked for.</summary>
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(20);

    /// <summary>Verifies that any app runs in its window until the user closes the window.</summary>
    /// <param name="cancellationToken">Ends the wait for the window.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyApp_RunsUntilTheUserClosesTheWindow(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        var side = Gen.Int[1, LargestSide];
        var text = Gen.String[1, LongestText];
        await Gen.Select(text, text, side, side).SampleAsync(
            async (applicationId, suffix, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var title = $"{Guid.NewGuid():N} {suffix}";
                using var content = new Column();
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                limit.CancelAfter(LongestWait);
                var closing = Task.Run(() => CloseAsync(title, limit.Token), limit.Token);

                // The window belongs to this thread, so it runs here before anything is awaited.
                UiApp.RunUntilClosed(Open(applicationId, content, new(title, width, height), RenderBackendPreference.Gpu));
                return await closing.ConfigureAwait(false);
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies that any title, size and backend open a window through the app on Windows, which closes when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindow_OpensOnWindowsAndCloses()
    {
        var checkedCases = 0;
        var side = Gen.Int[1, LargestSide];
        Gen.Select(Gen.String[1, LargestSide], Gen.String, side, side, Gen.Enum<RenderBackendPreference>()).Sample(
            (applicationId, title, width, height, preference) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var content = new Column();
                var ui = Open(applicationId, content, new(title, width, height), preference);
                var held = ui.IsOpen && ReferenceEquals(ui.Host.Content, content);
                ui.Close();
                UiApp.RunUntilClosed(ui);
                return held && !ui.IsOpen;
            },
            iter: FuzzCounts.Rare + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Opens a window for a tree, as an app head does.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">How the window opens.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <returns>The running window.</returns>
    private static UiWindow Open(string applicationId, Column content, UiWindowOptions options, RenderBackendPreference preference) =>
        UiApp.Attach(PlatformHost.OpenWindow(applicationId, preference, options.Logger), content, options);

    /// <summary>Asks a window to close, as its close button does, once it shows.</summary>
    /// <param name="title">The window's title.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>Whether the request was made.</returns>
    private static async Task<bool> CloseAsync(string title, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(Poll);
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            var window = NativeMethods.FindWindow(ClassName, title);
            if (window != 0)
            {
                return NativeMethods.PostMessage(window, CloseMessage, 0, 0) != 0;
            }
        }

        return false;
    }
}
