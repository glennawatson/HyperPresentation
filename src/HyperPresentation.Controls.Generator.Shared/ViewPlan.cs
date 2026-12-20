// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator;

/// <summary>What the generator writes for one layout, gathered in rented arrays while the layout is read and given back once frozen.</summary>
[DebuggerDisplay("ViewPlan: {Namespace}.{ClassName}")]
internal sealed class ViewPlan : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ViewPlan"/> class.</summary>
    /// <param name="layout">The layout file's name, for the attribute on the class.</param>
    /// <param name="ns">The class's namespace, or empty for the global namespace.</param>
    /// <param name="className">The class's name.</param>
    internal ViewPlan(string layout, string ns, string className)
    {
        Layout = layout;
        Namespace = ns;
        ClassName = className;
    }

    /// <summary>Gets the layout file's name.</summary>
    internal string Layout { get; }

    /// <summary>Gets the class's namespace, or empty.</summary>
    internal string Namespace { get; }

    /// <summary>Gets the class's name.</summary>
    internal string ClassName { get; }

    /// <summary>Gets the class's name with its namespace.</summary>
    internal string FullName => Namespace.Length == 0 ? ClassName : $"{Namespace}.{ClassName}";

    /// <summary>Gets or sets a value indicating whether the layout declares a control, which binds to itself.</summary>
    internal bool IsControl { get; set; }

    /// <summary>Gets or sets the view model type, fully qualified, or empty when the layout binds nothing.</summary>
    internal string ViewModel { get; set; } = string.Empty;

    /// <summary>Gets or sets the modifiers of the class's <c>OnBuilt</c> hook, or empty when the class does not implement it.</summary>
    internal string BuiltHook { get; set; } = string.Empty;

    /// <summary>Gets or sets the modifiers of the class's <c>OnBound</c> hook, or empty when the class does not implement it.</summary>
    internal string BoundHook { get; set; } = string.Empty;

    /// <summary>Gets the elements in build order; the first is the root.</summary>
    internal ArrayBuilder<ElementPlan> Elements { get; } = new();

    /// <summary>Gets the statements that fill the layout's icon set when the tree is built, as C#.</summary>
    internal ArrayBuilder<string> Icons { get; } = new();

    /// <summary>Gets the statements that set the built tree's top element up, as C# after the top element's variable and a dot.</summary>
    internal ArrayBuilder<string> Setup { get; } = new();

    /// <summary>Gets the statements of the bind method, as C#.</summary>
    internal ArrayBuilder<string> Bindings { get; } = new();

    /// <summary>Gets the storyboards, in the order they are written.</summary>
    internal ArrayBuilder<StoryboardSpec> Storyboards { get; } = new();

    /// <summary>Gets the properties of the types of object the layout binds to property grids.</summary>
    internal ArrayBuilder<PropertySourceSpec> Properties { get; } = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var element in Elements.WrittenSpan)
        {
            element.Dispose();
        }

        Elements.Dispose();
        Icons.Dispose();
        Setup.Dispose();
        Bindings.Dispose();
        Storyboards.Dispose();
        Properties.Dispose();
    }
}
