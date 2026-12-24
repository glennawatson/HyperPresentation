// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>A member of a benchmark's class that takes each of a set of values in turn.</summary>
/// <param name="Name">The member's name.</param>
/// <param name="Type">The member's type, fully named.</param>
/// <param name="Values">The expression that gives the values.</param>
public readonly record struct ParameterModel(string Name, string Type, string Values);
