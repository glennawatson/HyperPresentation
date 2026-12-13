// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>What the generated part of a native ledger class holds, frozen into plain values.</summary>
/// <param name="Namespace">The class's namespace, or empty.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="Unlisted">The public types with code that have no reason given.</param>
/// <param name="Stale">The types given a reason that the library no longer exports.</param>
[DebuggerDisplay("NativeLedgerModel: {ClassName}")]
internal sealed record NativeLedgerModel(string Namespace, string ClassName, string[] Unlisted, string[] Stale)
{
    /// <summary>Gets whether another model writes the same code, comparing the arrays item by item.</summary>
    /// <param name="other">The other model.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(NativeLedgerModel? other) =>
        other is not null
        && Namespace == other.Namespace
        && ClassName == other.ClassName
        && ArrayEquality.Equal(Unlisted, other.Unlisted)
        && ArrayEquality.Equal(Stale, other.Stale);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        ArrayEquality.Combine(ArrayEquality.Combine(ClassName.GetHashCode(), ArrayEquality.Hash(Unlisted)), ArrayEquality.Hash(Stale));
}
