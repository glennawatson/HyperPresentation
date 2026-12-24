// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>What one benchmark does, bound to an object of its class. The build writes each as plain calls, so none goes through reflection.</summary>
/// <param name="SetUp">Runs the setups of the class.</param>
/// <param name="Call">Calls the method a number of times.</param>
/// <param name="CleanUp">Runs the cleanups of the class and lets go of the object.</param>
public sealed record BenchmarkBody(Func<ValueTask> SetUp, Func<long, ValueTask> Call, Func<ValueTask> CleanUp);
