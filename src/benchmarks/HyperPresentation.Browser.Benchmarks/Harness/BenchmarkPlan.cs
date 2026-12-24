// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>How each benchmark is measured.</summary>
/// <param name="Filter">The text a benchmark's name must hold, or empty for all.</param>
/// <param name="WarmupRounds">The rounds run before the measured ones, so that what is measured is the settled cost.</param>
/// <param name="Rounds">The measured rounds.</param>
/// <param name="RoundMilliseconds">
/// How long one round is made to last, by the number of calls in it. A page's clock is coarse on purpose, a tenth of a millisecond in
/// Chromium and a whole one in Firefox, so a round must be long for the clock's step to be a small part of it.
/// </param>
public sealed record BenchmarkPlan(string Filter, int WarmupRounds, int Rounds, int RoundMilliseconds);
