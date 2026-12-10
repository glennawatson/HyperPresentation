// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A D-Bus call the caller stops waiting for leaves no unread failure behind. The helper is plain task code, so these run everywhere.</summary>
public sealed class DBusCallsTests
{
    /// <summary>The longest a failure may take to be read.</summary>
    private static readonly TimeSpan ReadWait = TimeSpan.FromSeconds(10);

    /// <summary>How a call ends.</summary>
    private enum Ending
    {
        /// <summary>The call answers.</summary>
        Answered = 0,

        /// <summary>The call fails.</summary>
        Failed = 1,

        /// <summary>The call is cancelled.</summary>
        Cancelled = 2,
    }

    /// <summary>
    /// The call handed back is the call given, ending as it ends, and its failure, and nothing else, is read once, whether the call
    /// ends before or after it is handed over.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveFailure_ReadsOnlyAFailureOnce()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Enum<Ending>(), Gen.Bool).SampleAsync(
            async (ending, endsFirst) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var failure = new IOException("The connection closed.");
                var read = new TaskCompletionSource<Exception[]>(TaskCreationOptions.RunContinuationsAsynchronously);
                var call = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                if (endsFirst)
                {
                    End(call, ending, failure);
                }

                var handed = DBusCalls.ObserveFailure(call.Task, failed => read.TrySetResult([.. failed.InnerExceptions]));
                if (!endsFirst)
                {
                    End(call, ending, failure);
                }

                // A failure set after the call is handed over is read on the thread pool, so it is waited for; nothing else is read.
                var wasRead = ending == Ending.Failed ? await read.Task.WaitAsync(ReadWait).ConfigureAwait(false) : null;
                var rightReading = ending == Ending.Failed ? wasRead is [var only] && ReferenceEquals(only, failure) : !read.Task.IsCompleted;
                return ReferenceEquals(handed, call.Task) && handed.Status == Expected(ending) && rightReading;
            },
            iter: FuzzCounts.Iterations);

        using (Assert.Multiple())
        {
            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
            await Assert.That(static () => DBusCalls.ObserveFailure(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => DBusCalls.ObserveFailure(Task.CompletedTask, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>The reader the calls use takes a failure and does nothing more with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveFailure_TakesAFailureQuietly()
    {
        var call = Task.FromException(new IOException("The connection closed."));

        var handed = DBusCalls.ObserveFailure(call);

        await Assert.That(handed).IsSameReferenceAs(call);
    }

    /// <summary>Ends a call.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ending">How it ends.</param>
    /// <param name="failure">The failure, when it fails.</param>
    private static void End(TaskCompletionSource call, Ending ending, Exception failure) => _ = ending switch
    {
        Ending.Answered => call.TrySetResult(),
        Ending.Failed => call.TrySetException(failure),
        _ => call.TrySetCanceled(),
    };

    /// <summary>Gets the status a call ends with.</summary>
    /// <param name="ending">How it ends.</param>
    /// <returns>The status.</returns>
    private static TaskStatus Expected(Ending ending) => ending switch
    {
        Ending.Answered => TaskStatus.RanToCompletion,
        Ending.Failed => TaskStatus.Faulted,
        _ => TaskStatus.Canceled,
    };
}
