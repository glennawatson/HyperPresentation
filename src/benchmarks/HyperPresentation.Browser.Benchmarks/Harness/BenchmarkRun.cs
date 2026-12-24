// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>
/// Measures one benchmark as BenchmarkDotNet does, in a page: its class is made and set up, the method is called in rounds long
/// enough for the page's coarse clock, and the mean time of a call is reported with its error and the bytes a call allocates.
/// </summary>
public static class BenchmarkRun
{
    /// <summary>The nanoseconds in a millisecond.</summary>
    private const double MillisecondNanoseconds = 1_000_000;

    /// <summary>The most a round's calls grow by in one step, as one short round says little of how long a long one takes.</summary>
    private const long MostGrowth = 8;

    /// <summary>How far past its length a round is aimed, so the next step is the last.</summary>
    private const double Overshoot = 1.1;

    /// <summary>The fewest rounds a deviation can be taken of.</summary>
    private const int FewestRounds = 2;

    /// <summary>The rounds' worth of time above which one call is the whole measurement.</summary>
    private const double SlowCallRounds = 20;

    /// <summary>The most calls a round is ever given, so a benchmark too quick to time still ends.</summary>
    private const long MostCalls = 1L << 40;

    /// <summary>
    /// The two-sided 99.9% points of Student's t distribution for 1 to 30 degrees of freedom, which turn the deviation of a few
    /// rounds into the error of their mean.
    /// </summary>
    private static readonly double[] StudentT =
    [
        636.619, 31.599, 12.924, 8.610, 6.869, 5.959, 5.408, 5.041, 4.781, 4.587,
        4.437, 4.318, 4.221, 4.140, 4.073, 4.015, 3.965, 3.922, 3.883, 3.850,
        3.819, 3.792, 3.768, 3.745, 3.725, 3.707, 3.690, 3.674, 3.659, 3.646,
    ];

    /// <summary>Measures a benchmark. A benchmark that cannot run in a page gives its reason and no numbers.</summary>
    /// <param name="benchmark">The benchmark.</param>
    /// <param name="plan">How to measure.</param>
    /// <returns>A task that gives the result.</returns>
    public static async Task<BenchmarkResult> MeasureAsync(BenchmarkCase benchmark, BenchmarkPlan plan)
    {
        BenchmarkBody body;
        try
        {
            body = benchmark.Create();
            await body.SetUp();
        }
        catch (Exception error)
        {
            return Refused(benchmark, ProblemOf("Setup", error));
        }

        BenchmarkResult result;
        try
        {
            result = await TimeAsync(benchmark, plan, body.Call);
        }
        catch (Exception error)
        {
            result = Refused(benchmark, ProblemOf("Call", error));
        }

        try
        {
            await body.CleanUp();
            return result;
        }
        catch (Exception error) when (result.Problem.Length == 0)
        {
            // The numbers were measured before the cleanup failed, so they are kept and the failure is said beside them.
            return result with { Problem = ProblemOf("Cleanup", error) };
        }
    }

    /// <summary>Computes the error of a mean: half the width of its 99.9% confidence interval.</summary>
    /// <param name="deviation">The standard deviation of the rounds.</param>
    /// <param name="rounds">The number of rounds.</param>
    /// <returns>The error, or nothing for fewer than two rounds.</returns>
    public static double ErrorOf(double deviation, int rounds)
    {
        if (rounds < FewestRounds)
        {
            return 0;
        }

        var freedom = Math.Min(rounds - 1, StudentT.Length);
        return StudentT[freedom - 1] * deviation / Math.Sqrt(rounds);
    }

    /// <summary>Times the rounds of a benchmark that is set up.</summary>
    /// <param name="benchmark">The benchmark.</param>
    /// <param name="plan">How to measure.</param>
    /// <param name="call">Calls the method a number of times.</param>
    /// <returns>A task that gives the result.</returns>
    private static async Task<BenchmarkResult> TimeAsync(BenchmarkCase benchmark, BenchmarkPlan plan, Func<long, ValueTask> call)
    {
        var target = plan.RoundMilliseconds * MillisecondNanoseconds;
        var calls = 1L;
        var first = await RoundAsync(call, calls);

        // A page has one thread and a call cannot be stopped, so a call that takes many rounds' time by itself is reported
        // from that one call. Warming it up and timing it ten times more would hold every benchmark after it for minutes.
        if (first >= target * SlowCallRounds)
        {
            return new(benchmark.Name, benchmark.Parameters, first, 0, 0, 0, 1, 1, string.Empty) { FirstCallNanoseconds = first };
        }

        calls = await CallsForARoundAsync(call, target);
        for (var round = 0; round < plan.WarmupRounds; round++)
        {
            _ = await RoundAsync(call, calls);
        }

        var times = new double[plan.Rounds];
        var allocated = 0L;
        for (var round = 0; round < times.Length; round++)
        {
            // The page is given its turn between rounds, so the browser stays alive and its own work is not timed.
            await Task.Yield();
            var before = GC.GetAllocatedBytesForCurrentThread();
            times[round] = await RoundAsync(call, calls) / calls;
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        var mean = 0.0;
        foreach (var time in times)
        {
            mean += time / times.Length;
        }

        var squares = 0.0;
        foreach (var time in times)
        {
            squares += (time - mean) * (time - mean);
        }

        var deviation = times.Length > 1 ? Math.Sqrt(squares / (times.Length - 1)) : 0;
        return new(benchmark.Name, benchmark.Parameters, mean, ErrorOf(deviation, times.Length), deviation, (double)allocated / (calls * times.Length), calls, times.Length, string.Empty)
        {
            FirstCallNanoseconds = first,
        };
    }

    /// <summary>Finds how many calls make a round last as long as it is meant to, by giving a round more calls until it does.</summary>
    /// <param name="call">Calls the method a number of times.</param>
    /// <param name="target">How long a round is meant to last, in nanoseconds.</param>
    /// <returns>A task that gives the number of calls.</returns>
    private static async ValueTask<long> CallsForARoundAsync(Func<long, ValueTask> call, double target)
    {
        var calls = 1L;
        while (true)
        {
            var took = await RoundAsync(call, calls);
            if (took >= target || calls >= MostCalls)
            {
                return calls;
            }

            calls = took <= 0 ? calls * MostGrowth : Math.Max(calls + 1, (long)Math.Min(calls * (double)MostGrowth, calls * target / took * Overshoot));
        }
    }

    /// <summary>Times one round.</summary>
    /// <param name="call">Calls the method a number of times.</param>
    /// <param name="calls">The number of calls.</param>
    /// <returns>A task that gives the nanoseconds the round took.</returns>
    private static async ValueTask<double> RoundAsync(Func<long, ValueTask> call, long calls)
    {
        var started = Stopwatch.GetTimestamp();
        await call(calls);
        return Stopwatch.GetElapsedTime(started).TotalMilliseconds * MillisecondNanoseconds;
    }

    /// <summary>Says what went wrong in one step of a benchmark, on one line.</summary>
    /// <param name="step">The step.</param>
    /// <param name="error">What was thrown.</param>
    /// <returns>The text.</returns>
    private static string ProblemOf(string step, Exception error) => $"{step}: {error.GetType().Name}: {error.Message}".ReplaceLineEndings(" ");

    /// <summary>Makes the result of a benchmark that was not measured.</summary>
    /// <param name="benchmark">The benchmark.</param>
    /// <param name="problem">Why not.</param>
    /// <returns>The result.</returns>
    private static BenchmarkResult Refused(BenchmarkCase benchmark, string problem) => new(benchmark.Name, benchmark.Parameters, 0, 0, 0, 0, 0, 0, problem);
}
