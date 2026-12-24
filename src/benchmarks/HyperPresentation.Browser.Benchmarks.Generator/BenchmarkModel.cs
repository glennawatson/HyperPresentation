// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Icons;

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>What the generator knows of one benchmark method, as plain values the compiler can compare between edits.</summary>
/// <param name="Type">The benchmark's class, fully named.</param>
/// <param name="Name">The name the benchmark is reported under: its class and its method.</param>
/// <param name="Holder">The name of the class written for it.</param>
/// <param name="Call">The statement that calls the method once.</param>
/// <param name="Refusal">Why the method cannot be called from written code, or nothing when it can.</param>
/// <param name="Parameters">The members of the class that take each of a set of values.</param>
/// <param name="SetUps">The statements that run before the method is measured.</param>
/// <param name="CleanUps">The statements that run after.</param>
public sealed record BenchmarkModel(
    string Type,
    string Name,
    string Holder,
    string Call,
    string Refusal,
    EquatableArray<ParameterModel> Parameters,
    EquatableArray<string> SetUps,
    EquatableArray<string> CleanUps);
