// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>One benchmark to measure: a method of a class, with one choice of the values its class takes.</summary>
/// <param name="Name">The name of the benchmark: its class and its method.</param>
/// <param name="Parameters">The values the class takes, as text: each member's name and value.</param>
/// <param name="Create">Makes the object of the class with its values, and what sets it up, calls it and cleans it up.</param>
public sealed record BenchmarkCase(string Name, string Parameters, Func<BenchmarkBody> Create);
