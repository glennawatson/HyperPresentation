// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>How the generated code builds one element.</summary>
[DebuggerDisplay("ElementPlan: {Variable} {TypeName}")]
internal sealed class ElementPlan : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ElementPlan"/> class.</summary>
    /// <param name="index">The element's place in build order.</param>
    /// <param name="typeName">The element's type, fully qualified.</param>
    /// <param name="parent">The place of the panel that holds it, or -1 for the root.</param>
    internal ElementPlan(int index, string typeName, int parent)
    {
        Index = index;
        TypeName = typeName;
        Parent = parent;
    }

    /// <summary>Gets the element's place in build order.</summary>
    internal int Index { get; }

    /// <summary>Gets the element's type, fully qualified.</summary>
    internal string TypeName { get; }

    /// <summary>Gets or sets where the layout names the element's type, or starts its object.</summary>
    internal TextSpan TypeSpan { get; set; }

    /// <summary>Gets the place of the panel that holds it, or -1 for the root and for an element a property holds.</summary>
    internal int Parent { get; }

    /// <summary>Gets or sets the property of another element that holds it.</summary>
    internal ElementSlot Slot { get; set; } = ElementSlot.None;

    /// <summary>Gets the local the build method keeps it in.</summary>
    internal string Variable => FormattableString.Invariant($"element{Index}");

    /// <summary>Gets or sets the property the generated class exposes it as, or empty when it is not named.</summary>
    internal string Property { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether bindings reach it, so the class keeps it in a field.</summary>
    internal bool Bound { get; set; }

    /// <summary>Gets or sets the local that holds the element's item views, or empty when it has none.</summary>
    internal string Items { get; set; } = string.Empty;

    /// <summary>Gets or sets the type of the element's items, while the layout is read, or <see langword="null"/>.</summary>
    internal Microsoft.CodeAnalysis.ITypeSymbol? ItemType { get; set; }

    /// <summary>Gets or sets the property of the element's part that takes its children, or empty when it takes them itself.</summary>
    internal string ContentPart { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the element was given children in the layout.</summary>
    internal bool HasChildren { get; set; }

    /// <summary>Gets or sets the member that fills the element with bound views, or empty when none does.</summary>
    internal string ViewsMember { get; set; } = string.Empty;

    /// <summary>Gets or sets the first of the element's signals read, or empty while none is.</summary>
    internal string FirstSignal { get; set; } = string.Empty;

    /// <summary>Gets the field the class keeps it in, by its place alone, so a binding read before the element's name reaches the same field.</summary>
    internal string Field => $"_{Variable}";

    /// <summary>Gets the assignments only its object initializer can make, to init-only properties, as C#.</summary>
    internal ArrayBuilder<string> Initializers { get; } = new();

    /// <summary>Gets the assignments to its settable properties, as C#, which a panel with children makes once it has them.</summary>
    internal ArrayBuilder<string> Assignments { get; } = new();

    /// <summary>Gets the names of the members the layout has written for the element.</summary>
    internal HashSet<string> Written { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the literals the layout writes into the element's properties, by property name.</summary>
    internal Dictionary<string, WrittenLiteral> Literals { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets or sets the number of items the layout lists in the element's <c>items</c>, or -1 when it lists none.</summary>
    internal int ItemCount { get; set; } = -1;

    /// <inheritdoc/>
    public void Dispose()
    {
        Initializers.Dispose();
        Assignments.Dispose();
    }
}
