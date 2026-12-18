// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>How the application answers a request to quit from the Dock, the Quit menu item or log out.</summary>
public sealed class CocoaTerminationTests
{
    /// <summary>The most calls of one run.</summary>
    private const int MostCalls = 12;

    /// <summary>The most windows a call reports open.</summary>
    private const int MostWindows = 3;

    /// <summary>The last of the calls: begin, a window closing and staying open.</summary>
    private const int LastCall = 2;

    /// <summary>The number of windows open in the tests of a wait.</summary>
    private const int TwoWindows = 2;

    /// <summary>The number of windows open in the test of a refusal.</summary>
    private const int ThreeWindows = 3;

    /// <summary>Verifies that a refusal cancels, however many windows are open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refused_Cancels()
    {
        var termination = new CocoaTermination(static _ => { });

        await Assert.That(termination.Begin(true, 0)).IsEqualTo(CocoaTermination.Cancel);
        await Assert.That(termination.Begin(true, ThreeWindows)).IsEqualTo(CocoaTermination.Cancel);
        await Assert.That(termination.Pending).IsFalse();
    }

    /// <summary>Verifies that with every window closed the application ends at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoWindowsOpen_EndsNow()
    {
        var termination = new CocoaTermination(static _ => { });

        await Assert.That(termination.Begin(false, 0)).IsEqualTo(CocoaTermination.Now);
        await Assert.That(termination.Pending).IsFalse();
    }

    /// <summary>Verifies that an open window makes AppKit wait, and that the last window closing sends the reply to end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowsOpen_WaitUntilTheLastClosesThenReplyYes()
    {
        List<bool> replies = [];
        var termination = new CocoaTermination(replies.Add);

        await Assert.That(termination.Begin(false, TwoWindows)).IsEqualTo(CocoaTermination.Later);
        await Assert.That(termination.Pending).IsTrue();

        termination.WindowClosed(1);
        await Assert.That(replies).IsEmpty();

        termination.WindowClosed(0);
        await Assert.That(replies).IsEquivalentTo([true]);
        await Assert.That(termination.Pending).IsFalse();
    }

    /// <summary>Verifies that the app staying open replies no, once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refuse_RepliesNoOnce()
    {
        List<bool> replies = [];
        var termination = new CocoaTermination(replies.Add);
        _ = termination.Begin(false, 1);

        termination.Refuse();
        termination.Refuse();
        termination.WindowClosed(0);

        await Assert.That(replies).IsEquivalentTo([false]);
    }

    /// <summary>Verifies that nothing is replied while no quit waits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NothingPending_RepliesNothing()
    {
        List<bool> replies = [];
        var termination = new CocoaTermination(replies.Add);

        termination.WindowClosed(0);
        termination.Refuse();

        await Assert.That(replies).IsEmpty();
    }

    /// <summary>Verifies that a missing reply callback is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoReply_IsRefused() => await Assert.That(static () => new CocoaTermination(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies, for any calls, that AppKit is replied to at most once for each wait and never when none waits.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyCalls_ReplyOncePerWait() =>
        Gen.Select(Gen.Int[0, LastCall], Gen.Int[0, MostWindows]).Array[0, MostCalls]
            .Sample(
                static calls =>
                {
                    var replies = 0;
                    var waits = 0;
                    var termination = new CocoaTermination(_ => { replies++; });
                    foreach (var (call, open) in calls)
                    {
                        switch (call)
                        {
                            case 0:
                            {
                                var wasPending = termination.Pending;
                                if (termination.Begin(false, open) == CocoaTermination.Later && !wasPending)
                                {
                                    waits++;
                                }

                                break;
                            }

                            case 1:
                            {
                                termination.WindowClosed(open);
                                break;
                            }

                            default:
                            {
                                termination.Refuse();
                                break;
                            }
                        }
                    }

                    return replies <= waits && (replies == waits) == !termination.Pending;
                },
                iter: FuzzCounts.Iterations);
}
