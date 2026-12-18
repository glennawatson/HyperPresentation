// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Fuzzes what the macOS monitor tells, with its calls made in any order on the main thread.</summary>
public sealed class CocoaSystemMonitorFuzzTests
{
    /// <summary>The most calls of one run.</summary>
    private const int MostCalls = 16;

    /// <summary>The call that compares the appearance.</summary>
    private const int Follow = 0;

    /// <summary>The call that reads the preferences again.</summary>
    private const int Refresh = 1;

    /// <summary>The call that reports new displays.</summary>
    private const int Displays = 2;

    /// <summary>The call that raises a notice.</summary>
    private const int Raise = 3;

    /// <summary>Verifies calls in any order: nothing is told of preferences that have not changed, and each notice and display change is told once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public Task AnyCalls_TellOnlyWhatChanged() =>
        Gen.Select(Gen.Int[Follow, Raise], Gen.Int[(int)SystemNoticeKind.Suspending, (int)SystemNoticeKind.SessionEnding]).Array[0, MostCalls]
            .SampleAsync(static calls => MainThread.RunAsync(() => Run(calls)), iter: FuzzCounts.CostlyIterations, threads: 1);

    /// <summary>Makes the calls on a monitor.</summary>
    /// <param name="calls">Each call and the notice it raises.</param>
    /// <returns><see langword="true"/> when what was told is what the calls made.</returns>
    private static bool Run((int Call, int Kind)[] calls)
    {
        var displays = 0;
        var expectedDisplays = 0;
        using var monitor = new CocoaSystemMonitor(NSApplication.SharedApplication.Object, () => displays++);
        var first = monitor.Preferences;
        var heard = new List<SystemNoticeKind>();
        var expected = new List<SystemNoticeKind>();
        using var watching = monitor.Notices.Subscribe(notice => heard.Add(notice.Kind));
        foreach (var (call, kind) in calls)
        {
            switch (call)
            {
                case Follow:
                {
                    monitor.Follow();
                    break;
                }

                case Refresh:
                {
                    monitor.Refresh();
                    break;
                }

                case Displays:
                {
                    monitor.DisplaysChanged();
                    expectedDisplays++;
                    break;
                }

                default:
                {
                    _ = monitor.Raise((SystemNoticeKind)kind);
                    expected.Add((SystemNoticeKind)kind);
                    break;
                }
            }
        }

        return monitor.Preferences == first && heard.SequenceEqual(expected) && displays == expectedDisplays;
    }
}
