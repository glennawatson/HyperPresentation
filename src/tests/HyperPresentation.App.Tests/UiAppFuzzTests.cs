// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.App.Tests;

/// <summary>Fuzzes the parts of the app entry point that need no native window, over a window in memory.</summary>
public sealed class UiAppFuzzTests
{
    /// <summary>The largest side of a window.</summary>
    private const int LargestSide = 200;

    /// <summary>The most labels in a tree.</summary>
    private const int MostLabels = 6;

    /// <summary>Verifies that any operating system chooses its own windows, Linux when it is neither of the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySystem_ChoosesItsOwnWindows()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (isWindows, isMacOS) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var chosen = UiApp.Choose(isWindows, isMacOS);
                return (chosen == NativePlatform.Windows) == isWindows && (chosen == NativePlatform.MacOS) == (isMacOS && !isWindows);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any app and backend are refused where no window can be opened for them: a plain macOS target, and no name or options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequestThatCannotOpen_IsRefused()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String.Null(), Gen.Enum<RenderBackendPreference>()).Sample(
            (applicationId, preference) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var content = new Column();
                var options = new UiWindowOptions("Refused", LargestSide, LargestSide);
                var unnamed = string.IsNullOrEmpty(applicationId);
                return Throws<PlatformNotSupportedException>(() => PlatformWindows.Open(NativePlatform.MacOS, applicationId!, preference, NullLogger.Instance))
                    && Throws<ArgumentException>(() => UiApp.Open(applicationId!, content, unnamed ? options : null!, preference));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any tree is held by its window until it is closed, and a tree that is taken already closes the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTree_IsRunUntilClosedOrRefused()
    {
        var checkedCases = 0;
        var side = Gen.Int[1, LargestSide];
        Gen.Select(Gen.String, side, side, Gen.Int[1, MostLabels], Gen.Int[0, MostLabels]).Sample(
            (title, width, height, labels, taken) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var window = new FakeWindow(width, height);
                using var content = new Column();
                for (var i = 0; i < labels; i++)
                {
                    content.Add(new Label { Text = title });
                }

                var options = new UiWindowOptions(title, width, height);
                if (taken < labels)
                {
                    // A child of another tree cannot be the root of a window.
                    return Throws<InvalidOperationException>(() => UiApp.Attach(new(window, window), content.Children[taken], options)) && window.IsDisposed;
                }

                var ui = UiApp.Attach(new(window, window), content, options);
                window.WhenPumped = ui.Close;
                var held = ReferenceEquals(ui.Host.Content, content);
                UiApp.RunUntilClosed(ui);
                return held && window.Pumped == 1 && !ui.IsOpen && window.IsDisposed;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any title, size and backend open a window through the app on Windows, which closes when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    [Category("Fuzz")]
    public async Task AnyWindow_OpensOnWindowsAndCloses()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The plain .NET targets open Win32 windows only on Windows.");
            return;
        }

        var checkedCases = 0;
        var side = Gen.Int[1, LargestSide];
        Gen.Select(Gen.String[1, LargestSide], Gen.String, side, side, Gen.Enum<RenderBackendPreference>()).Sample(
            (applicationId, title, width, height, preference) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var content = new Column();
                var ui = UiApp.Open(applicationId, content, new(title, width, height), preference);
                var held = ui.IsOpen && ReferenceEquals(ui.Host.Content, content);
                ui.Close();
                UiApp.RunUntilClosed(ui);
                return held && !ui.IsOpen;
            },
            iter: FuzzCounts.Rare + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Determines whether an action throws an exception of a kind.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>Whether it threw that kind.</returns>
    private static bool Throws<T>(Func<object> action)
        where T : Exception
    {
        try
        {
            _ = action();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }
}
