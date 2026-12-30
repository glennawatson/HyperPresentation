// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>What measuring one benchmark gave.</summary>
/// <param name="Name">The benchmark's class and method.</param>
/// <param name="Parameters">The values its class took, or empty.</param>
/// <param name="MeanNanoseconds">The mean time of one call.</param>
/// <param name="ErrorNanoseconds">Half the width of the 99.9% confidence interval of the mean, which is what BenchmarkDotNet reports as the error.</param>
/// <param name="DeviationNanoseconds">The standard deviation of the measured rounds.</param>
/// <param name="AllocatedBytes">The managed bytes one call allocates, which is counted and not timed.</param>
/// <param name="CallsEachRound">The calls in one measured round.</param>
/// <param name="Rounds">The measured rounds.</param>
/// <param name="Problem">Why the benchmark could not be measured, or empty.</param>
public sealed record BenchmarkResult(
    string Name,
    string Parameters,
    double MeanNanoseconds,
    double ErrorNanoseconds,
    double DeviationNanoseconds,
    double AllocatedBytes,
    long CallsEachRound,
    int Rounds,
    string Problem)
{
    /// <summary>
    /// Gets the time of the very first call, before anything was warmed. In a page the runtime prepares each method the first time
    /// it runs, so this is what a user waits for the first time, and it is far more than the mean.
    /// </summary>
    public double FirstCallNanoseconds { get; init; }
}
