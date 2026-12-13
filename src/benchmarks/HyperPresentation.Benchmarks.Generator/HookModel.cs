// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>One set-up or clean-up method.</summary>
/// <param name="Kind">Which hook.</param>
/// <param name="TypeName">The class's global name.</param>
/// <param name="Method">The method name.</param>
/// <param name="Awaits">Whether the method returns a task.</param>
/// <param name="HasResult">Whether the task carries a result to drop.</param>
/// <param name="Targets">The benchmark names the hook is limited to; empty for all.</param>
internal readonly record struct HookModel(HookKind Kind, string TypeName, string Method, bool Awaits, bool HasResult, string[] Targets)
{
    /// <summary>Gets whether two hooks are the same, comparing their targets item by item so the pipeline caches them.</summary>
    /// <param name="other">The other hook.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(HookModel other) =>
        Kind == other.Kind
        && TypeName == other.TypeName
        && Method == other.Method
        && Awaits == other.Awaits
        && HasResult == other.HasResult
        && ArrayEquality.Equal(Targets, other.Targets);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = ArrayEquality.Combine(TypeName.GetHashCode(), Method.GetHashCode());
        hash = ArrayEquality.Combine(hash, (int)Kind);
        return ArrayEquality.Combine(hash, ArrayEquality.Hash(Targets));
    }

    /// <summary>Gets whether the hook covers a benchmark: every benchmark when it names none, otherwise the ones it names.</summary>
    /// <param name="benchmark">The benchmark's method name.</param>
    /// <returns><see langword="true"/> when the hook runs for it.</returns>
    internal bool Covers(string benchmark) => Targets.Length == 0 || System.Array.IndexOf(Targets, benchmark) >= 0;
}
