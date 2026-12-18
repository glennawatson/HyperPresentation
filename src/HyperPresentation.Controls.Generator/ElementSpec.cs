// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator;

/// <summary>How the generated code builds one element, frozen into plain values.</summary>
/// <param name="TypeName">The element's type, fully qualified.</param>
/// <param name="Parent">The place of the panel that holds it, or -1 for the root and for a context menu.</param>
/// <param name="MenuOf">The place of the element whose context menu it is, or -1.</param>
/// <param name="Variable">The local the build method keeps it in.</param>
/// <param name="Field">The field the class keeps it in.</param>
/// <param name="Property">The property the class exposes it as, or empty.</param>
/// <param name="Kept">Whether the class keeps it in a field, because it is named or bound.</param>
/// <param name="Initializers">The assignments to its init-only properties, as C#.</param>
/// <param name="Assignments">The assignments to its settable properties, as C#.</param>
[DebuggerDisplay("ElementSpec: {Variable} {TypeName}")]
internal sealed record ElementSpec(string TypeName, int Parent, int MenuOf, string Variable, string Field, string Property, bool Kept, string[] Initializers, string[] Assignments)
{
    /// <summary>Gets the property of the part that takes the element's children, or empty when it takes them itself.</summary>
    internal string ContentPart { get; init; } = string.Empty;

    /// <summary>Gets whether another spec builds the same element, comparing the initializers item by item.</summary>
    /// <param name="other">The other spec.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(ElementSpec? other) =>
        other is not null
        && SamePlace(other)
        && TypeName == other.TypeName
        && Variable == other.Variable
        && Field == other.Field
        && Property == other.Property
        && Kept == other.Kept
        && ArrayEquality.Equal(Initializers, other.Initializers)
        && ArrayEquality.Equal(Assignments, other.Assignments);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = ArrayEquality.Combine(ArrayEquality.Combine(TypeName.GetHashCode(), Parent), MenuOf);
        hash = ArrayEquality.Combine(hash, Variable.GetHashCode());
        hash = ArrayEquality.Combine(hash, Property.GetHashCode());
        hash = ArrayEquality.Combine(hash, Kept ? 1 : 0);
        hash = ArrayEquality.Combine(hash, ArrayEquality.Hash(Initializers));
        return ArrayEquality.Combine(hash, ArrayEquality.Hash(Assignments));
    }

    /// <summary>Freezes an element's plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The spec.</returns>
    internal static ElementSpec From(ElementPlan plan) =>
        new(plan.TypeName, plan.Parent, plan.MenuOf, plan.Variable, plan.Field, plan.Property, plan.Property.Length > 0 || plan.Bound, plan.Initializers.ToArray(), plan.Assignments.ToArray())
        {
            ContentPart = plan.ContentPart,
        };

    /// <summary>Gets whether another spec sits in the same place of the tree.</summary>
    /// <param name="other">The other spec.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private bool SamePlace(ElementSpec other) => Parent == other.Parent && MenuOf == other.MenuOf && ContentPart == other.ContentPart;
}
