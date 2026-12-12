// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>How the generated code builds one element, frozen into plain values.</summary>
/// <param name="TypeName">The element's type, fully qualified.</param>
/// <param name="Parent">The place of the panel that holds it, or -1 for the root.</param>
/// <param name="Variable">The local the build method keeps it in.</param>
/// <param name="Field">The field the class keeps it in.</param>
/// <param name="Property">The property the class exposes it as, or empty.</param>
/// <param name="Kept">Whether the class keeps it in a field, because it is named or bound.</param>
/// <param name="Initializers">The property assignments of its object initializer, as C#.</param>
[DebuggerDisplay("ElementSpec: {Variable} {TypeName}")]
internal sealed record ElementSpec(string TypeName, int Parent, string Variable, string Field, string Property, bool Kept, EquatableArray<string> Initializers)
{
    /// <summary>Freezes an element's plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The spec.</returns>
    internal static ElementSpec From(ElementPlan plan) =>
        new(plan.TypeName, plan.Parent, plan.Variable, plan.Field, plan.Property, plan.Property.Length > 0 || plan.Bound, EquatableArray<string>.From(plan.Initializers));
}
