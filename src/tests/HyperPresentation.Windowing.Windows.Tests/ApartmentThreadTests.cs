// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Shell;
using PlatformCalls = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the thread the Shell dialogs run on. These run only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class ApartmentThreadTests
{
    /// <summary>The message that ends a thread's message loop.</summary>
    private const uint QuitMessage = 0x0012;

    /// <summary>The size of a 64 bit <c>MSG</c>.</summary>
    private const int MessageSize = 48;

    /// <summary>How long a thread is given to receive a quit message.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Verifies that work from a multithreaded apartment runs in a single threaded one and gives back its result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Work_RunsInASingleThreadedApartment()
    {
        var ran = await Task.Run(static () => ApartmentThread.Run(static () => Thread.CurrentThread.GetApartmentState()));

        await Assert.That(ran).IsEqualTo(ApartmentState.STA);
    }

    /// <summary>Verifies that any result comes back to the caller, from either apartment.</summary>
    [Test]
    public void Result_ComesBack() =>
        Gen.Int.Sample(static value => ApartmentThread.Run(() => value) == value, iter: 20);

    /// <summary>Verifies that a thread already in a single threaded apartment runs the work itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Work_StaysOnASingleThreadedCaller()
    {
        var same = await StaThreadRunner.RunAsync(static () =>
        {
            var caller = Environment.CurrentManagedThreadId;
            return ApartmentThread.Run(static () => Environment.CurrentManagedThreadId) == caller;
        });

        await Assert.That(same).IsTrue();
    }

    /// <summary>Verifies that a failure of the work is thrown to the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_IsThrownToTheCaller() =>
        await Assert.That(static () => Task.Run(static () => ApartmentThread.Run<int>(static () => throw new IOException("refused"))))
            .Throws<IOException>();

    /// <summary>Verifies that a request to quit the caller's message loop reaches the working thread and is kept for the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuitRequest_ReachesTheWorkAndTheCaller()
    {
        var seen = await Task.Run(static () =>
        {
            var caller = PlatformCalls.GetCurrentThreadId();
            var reached = ApartmentThread.Run(() =>
            {
                // Looking at the queue makes it, so that the passed on message has somewhere to go.
                _ = Quits();
                _ = PlatformCalls.PostThreadMessage(caller, QuitMessage, 0, 0);
                return SpinWait.SpinUntil(Quits, Timeout);
            });

            return reached && SpinWait.SpinUntil(Quits, Timeout);
        });

        await Assert.That(seen).IsTrue();
    }

    /// <summary>Verifies that the work can post to a caller that had made no message call of its own, as a new thread has not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Post_FromTheWorkToANewCaller_Arrives()
    {
        const int callers = 50;
        var posted = 0;
        for (var i = 0; i < callers; i++)
        {
            var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var caller = new Thread(() =>
            {
                var id = PlatformCalls.GetCurrentThreadId();
                source.SetResult(ApartmentThread.Run(() => PlatformCalls.PostThreadMessage(id, 0, 0, 0) != 0));
            }) { IsBackground = true };
            caller.SetApartmentState(ApartmentState.MTA);
            caller.Start();
            posted += await source.Task ? 1 : 0;
        }

        await Assert.That(posted).IsEqualTo(callers);
    }

    /// <summary>Takes the next message off the calling thread's queue.</summary>
    /// <returns><see langword="true"/> when it asked the thread to quit.</returns>
    private static bool Quits()
    {
        Span<byte> message = stackalloc byte[MessageSize];
        return PlatformCalls.PeekMessage(message, 0, 0, 0, 1) != 0 && MemoryMarshal.Read<uint>(message[sizeof(long)..]) == QuitMessage;
    }
}
