// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.Benchmarks;
using HyperPresentation.Benchmarks.Harness;
using HyperPresentation.Platform;

// A sweep of every benchmark has to end in minutes, so by default each gets few, short rounds: enough to rank them and find what
// is slow. A round is still a hundred times Firefox's clock of whole milliseconds. Ask for more rounds, and longer ones, with a
// filter when one benchmark's number has to be exact.
const int DefaultWarmupRounds = 1;

const int DefaultRounds = 5;

const int DefaultRoundMilliseconds = 100;

using var module = await JSHost.ImportAsync(PageMethods.Module, "/bench.js");

await PlatformHost.PrepareAsync(CancellationToken.None);

// The page's address chooses what is measured and how, so one published page serves every run.
var plan = new BenchmarkPlan(
    PageMethods.Query("filter"),
    NumberOf("warmup", DefaultWarmupRounds),
    NumberOf("rounds", DefaultRounds),
    NumberOf("milliseconds", DefaultRoundMilliseconds));

var benchmarks = BenchmarkCatalog.Find(plan.Filter);

await PageMethods.SendAsync("/started", BenchmarkJson.Started(benchmarks.Count, plan));

foreach (var benchmark in benchmarks)
{
    // The runner is told what is about to be measured, so a run that is stopped says what it was stopped in.
    await PageMethods.SendAsync("/starting", $"{benchmark.Name} [{benchmark.Parameters}]");
    var result = await BenchmarkRun.MeasureAsync(benchmark, plan);
    await PageMethods.SendAsync("/result", BenchmarkJson.Result(result));
}

await PageMethods.SendAsync("/finished", BenchmarkJson.Finished(PageMethods.PageFacts()));

static int NumberOf(string name, int otherwise) =>
    int.TryParse(PageMethods.Query(name), NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : otherwise;
