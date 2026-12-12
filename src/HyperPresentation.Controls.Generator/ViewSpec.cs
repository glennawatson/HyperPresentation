// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// What the generator writes for one layout, frozen into plain values once the layout is read, so the build compares it with the
/// last build's and writes nothing when it has not changed. It holds no symbols; every type is already written out as C#.
/// </summary>
/// <param name="Layout">The layout file's name.</param>
/// <param name="Namespace">The class's namespace, or empty.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="ViewModel">The view model type as C#, or empty when the layout binds nothing.</param>
/// <param name="BuiltHook">The access modifier of the class's <c>OnBuilt</c> hook, or empty.</param>
/// <param name="BoundHook">The access modifier of the class's <c>OnBound</c> hook, or empty.</param>
/// <param name="Elements">The elements in build order; the first is the root.</param>
/// <param name="Bindings">The statements of the bind method, as C#.</param>
[DebuggerDisplay("ViewSpec: {Namespace}.{ClassName}")]
internal sealed record ViewSpec(
    string Layout,
    string Namespace,
    string ClassName,
    string ViewModel,
    string BuiltHook,
    string BoundHook,
    EquatableArray<ElementSpec> Elements,
    EquatableArray<string> Bindings)
{
    /// <summary>Gets the class's full name.</summary>
    internal string FullName => Namespace.Length == 0 ? ClassName : $"{Namespace}.{ClassName}";

    /// <summary>Freezes a plan read from a layout.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The spec.</returns>
    internal static ViewSpec From(ViewPlan plan)
    {
        var elements = new List<ElementSpec>(plan.Elements.Count);
        foreach (var element in plan.Elements)
        {
            elements.Add(ElementSpec.From(element));
        }

        return new(
            plan.Layout,
            plan.Namespace,
            plan.ClassName,
            plan.ViewModel,
            plan.BuiltHook,
            plan.BoundHook,
            EquatableArray<ElementSpec>.From(elements),
            EquatableArray<string>.From(plan.Bindings));
    }
}
