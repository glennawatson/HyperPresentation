// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>What the generated part of an element catalogue class holds, frozen into plain C# fragments.</summary>
/// <param name="Namespace">The class's namespace, or empty.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="ElementType">The element interface, fully qualified.</param>
/// <param name="Entries">Each element kind's construction, as a C# expression.</param>
/// <param name="Calls">Each element kind's generator of calls, as a C# expression.</param>
/// <param name="Edges">Each element kind's edge calls, as the statements of an iterator.</param>
/// <param name="Disposable">Every element type a test can make without arguments, fully qualified, internal ones included.</param>
/// <param name="Ungenerated">The parameter types of public element members that no generator makes and no attribute expects.</param>
[DebuggerDisplay("ElementCatalogueModel: {ClassName} {Entries.Length} elements")]
internal sealed record ElementCatalogueModel(
    string Namespace,
    string ClassName,
    string ElementType,
    string[] Entries,
    string[] Calls,
    string[] Edges,
    string[] Disposable,
    string[] Ungenerated)
{
    /// <summary>Gets whether another model writes the same code, comparing the arrays item by item.</summary>
    /// <param name="other">The other model.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(ElementCatalogueModel? other) =>
        other is not null
        && Namespace == other.Namespace
        && ClassName == other.ClassName
        && ElementType == other.ElementType
        && ArrayEquality.Equal(Entries, other.Entries)
        && ArrayEquality.Equal(Calls, other.Calls)
        && ArrayEquality.Equal(Edges, other.Edges)
        && ArrayEquality.Equal(Disposable, other.Disposable)
        && ArrayEquality.Equal(Ungenerated, other.Ungenerated);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = ArrayEquality.Combine(ClassName.GetHashCode(), ArrayEquality.Hash(Entries));
        hash = ArrayEquality.Combine(hash, ArrayEquality.Hash(Calls));
        return ArrayEquality.Combine(hash, ArrayEquality.Hash(Edges));
    }
}
