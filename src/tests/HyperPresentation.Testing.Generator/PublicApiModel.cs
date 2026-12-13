// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>What the generated part of a fuzz class holds for one library, frozen into plain values.</summary>
/// <param name="Namespace">The class's namespace, or empty.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="Calls">Each fuzzed member's generator of calls, as a C# expression.</param>
/// <param name="Unfuzzed">The members neither fuzzed, nor taking a value another test supplies, nor explained.</param>
/// <param name="Stale">The explained names that match no member.</param>
/// <param name="UnfuzzedTypes">The public types with code fuzzed neither here nor by another test.</param>
/// <param name="StaleTypes">The types named as fuzzed elsewhere that are fuzzed here or no longer exported.</param>
/// <param name="TypeCount">The number of static classes and values whose members are fuzzed.</param>
[DebuggerDisplay("PublicApiModel: {ClassName} {Calls.Length} calls")]
internal sealed record PublicApiModel(
    string Namespace,
    string ClassName,
    string[] Calls,
    string[] Unfuzzed,
    string[] Stale,
    string[] UnfuzzedTypes,
    string[] StaleTypes,
    int TypeCount)
{
    /// <summary>Gets whether another model writes the same code, comparing the arrays item by item.</summary>
    /// <param name="other">The other model.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(PublicApiModel? other) =>
        other is not null
        && Namespace == other.Namespace
        && ClassName == other.ClassName
        && TypeCount == other.TypeCount
        && ArrayEquality.Equal(Calls, other.Calls)
        && ArrayEquality.Equal(Unfuzzed, other.Unfuzzed)
        && ArrayEquality.Equal(Stale, other.Stale)
        && ArrayEquality.Equal(UnfuzzedTypes, other.UnfuzzedTypes)
        && ArrayEquality.Equal(StaleTypes, other.StaleTypes);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = ArrayEquality.Combine(Namespace.GetHashCode(), ClassName.GetHashCode());
        hash = ArrayEquality.Combine(hash, ArrayEquality.Hash(Calls));
        hash = ArrayEquality.Combine(hash, ArrayEquality.Hash(Unfuzzed));
        return ArrayEquality.Combine(hash, TypeCount);
    }
}
