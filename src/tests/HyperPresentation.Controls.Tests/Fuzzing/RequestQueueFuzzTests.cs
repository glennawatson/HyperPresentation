// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the queue the render scheduler takes work from against a sorted list, and the wait that decides who resumes a page that was being prepared.</summary>
public sealed class RequestQueueFuzzTests
{
    /// <summary>The most steps one case takes.</summary>
    private const int MostSteps = 80;

    /// <summary>The number of different stamps a case can use, small so that ties happen.</summary>
    private const int StampRange = 12;

    /// <summary>Gets steps that put a request in with a stamp, or take the first out.</summary>
    private static Gen<int[]> Steps => Gen.Int[-1, StampRange].Array[1, MostSteps];

    /// <summary>Verifies that dequeuing always gives the request with the smallest stamp, a request that came in comes out once, and the count follows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrderOfSteps_DequeuesTheSmallestStampFirst()
    {
        var checkedCases = 0;
        Steps.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var queue = new RequestQueue();
                var model = new List<QueuedRequest>();
                var serial = 0;
                foreach (var step in steps)
                {
                    if (step >= 0)
                    {
                        serial++;
                        var item = new QueuedRequest(new(serial, 0, 0, 0, 0, 0), step);
                        queue.Enqueue(item);
                        model.Add(item);
                    }
                    else if (!AgreesOnDequeue(queue, model))
                    {
                        return false;
                    }

                    if (queue.Count != model.Count)
                    {
                        return false;
                    }
                }

                while (model.Count > 0)
                {
                    if (!AgreesOnDequeue(queue, model))
                    {
                        return false;
                    }
                }

                return !queue.TryDequeue(out var none) && none == default && queue.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that of the two sides of a page being prepared, the one that arrives second is told, whichever it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EitherOrder_TellsExactlyOneSide()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            readyFirst =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wait = new PreparationWait();
                var first = readyFirst ? wait.ReadyBeforeReturn() : wait.ArrivedAfterReturn();
                var second = readyFirst ? wait.ArrivedAfterReturn() : wait.ReadyBeforeReturn();
                return !first && second;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that two threads racing to finish a wait never both claim it, and never both leave it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TwoThreadsRacing_ExactlyOneIsTold()
    {
        var checkedCases = 0;
        await Gen.Bool.SampleAsync(
            async readyStarts =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wait = new PreparationWait();
                var first = readyStarts ? Task.Run(wait.ReadyBeforeReturn) : Task.Run(wait.ArrivedAfterReturn);
                var second = readyStarts ? Task.Run(wait.ArrivedAfterReturn) : Task.Run(wait.ReadyBeforeReturn);
                var results = await Task.WhenAll(first, second);
                return results[0] != results[1];
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Dequeues from the queue and the model and tells whether they agree.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="model">The list the queue is checked against.</param>
    /// <returns><see langword="true"/> when both were empty, or both gave a request with the smallest stamp.</returns>
    private static bool AgreesOnDequeue(RequestQueue queue, List<QueuedRequest> model)
    {
        var any = queue.TryDequeue(out var got);
        if (model.Count == 0)
        {
            return !any && got == default;
        }

        var least = model.Min(static item => item.Stamp);
        var index = model.FindIndex(item => item == got);
        if (!any || index < 0 || got.Stamp != least)
        {
            return false;
        }

        model.RemoveAt(index);
        return true;
    }
}
