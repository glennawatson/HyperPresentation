// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>The types the generator checks layouts against, looked up once per compilation.</summary>
[DebuggerDisplay("KnownSymbols")]
internal sealed class KnownSymbols
{
    /// <summary>The namespace element type names are looked up in when they have none of their own.</summary>
    internal const string ElementsNamespace = "HyperPresentation.Controls.Elements.";

    /// <summary>The number of <c>ElementShape.Children</c>, the shape of a panel.</summary>
    internal const int PanelShape = 1;

    /// <summary>Initializes a new instance of the <see cref="KnownSymbols"/> class.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="element">The element interface.</param>
    /// <param name="panel">The panel interface.</param>
    private KnownSymbols(Compilation compilation, INamedTypeSymbol element, INamedTypeSymbol panel)
    {
        Compilation = compilation;
        Element = element;
        Panel = panel;
        Generated = compilation.GetTypeByMetadataName($"{ElementsNamespace}GeneratedElementAttribute");
        Observable = compilation.GetTypeByMetadataName("System.IObservable`1");
        Observer = compilation.GetTypeByMetadataName("System.IObserver`1");
        UserChanges = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Declarative.UserChangesAttribute");
        DisplayText = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Declarative.DisplayTextAttribute");
        StringArray = compilation.CreateArrayTypeSymbol(compilation.GetSpecialType(SpecialType.System_String));
        Notifier = compilation.GetTypeByMetadataName("System.ComponentModel.INotifyPropertyChanged");
        Command = compilation.GetTypeByMetadataName("System.Windows.Input.ICommand");
        Sequence = compilation.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1");
    }

    /// <summary>Gets the compilation.</summary>
    internal Compilation Compilation { get; }

    /// <summary>Gets the element interface, <c>IElement</c>.</summary>
    internal INamedTypeSymbol Element { get; }

    /// <summary>Gets the panel interface, <c>IPanel</c>.</summary>
    internal INamedTypeSymbol Panel { get; }

    /// <summary>Gets the attribute that marks a control whose element members are generated.</summary>
    internal INamedTypeSymbol? Generated { get; }

    /// <summary>Gets <c>IObservable&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observable { get; }

    /// <summary>Gets <c>IObserver&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observer { get; }

    /// <summary>Gets the attribute that names a property's signal of user changes.</summary>
    internal INamedTypeSymbol? UserChanges { get; }

    /// <summary>Gets the attribute that marks a property whose text people read, or <see langword="null"/> before it existed.</summary>
    internal INamedTypeSymbol? DisplayText { get; }

    /// <summary>Gets <c>string[]</c>.</summary>
    internal IArrayTypeSymbol StringArray { get; }

    /// <summary>Gets <c>INotifyPropertyChanged</c>, whose properties a binding follows.</summary>
    internal INamedTypeSymbol? Notifier { get; }

    /// <summary>Gets <c>ICommand</c>, which a signal can run.</summary>
    internal INamedTypeSymbol? Command { get; }

    /// <summary>Gets <c>IEnumerable&lt;T&gt;</c>, whose items an item binding shows.</summary>
    internal INamedTypeSymbol? Sequence { get; }

    /// <summary>Looks the types up.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The types, or <see langword="null"/> when HyperPresentation.Controls is not referenced.</returns>
    internal static KnownSymbols? From(Compilation compilation)
    {
        var element = compilation.GetTypeByMetadataName($"{ElementsNamespace}IElement");
        var panel = compilation.GetTypeByMetadataName($"{ElementsNamespace}IPanel");
        return element is null || panel is null ? null : new KnownSymbols(compilation, element, panel);
    }

    /// <summary>Gets whether a type implements an interface, or is that interface.</summary>
    /// <param name="type">The type.</param>
    /// <param name="face">The interface.</param>
    /// <returns><see langword="true"/> when it is or implements it.</returns>
    internal static bool Implements(ITypeSymbol type, ITypeSymbol face)
    {
        if (SymbolEqualityComparer.Default.Equals(type, face))
        {
            return true;
        }

        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, face))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the shape a type's <c>GeneratedElementAttribute</c> names. A generator cannot see the interfaces another generator adds
    /// in the same compilation, so a control declared there is known by its attribute.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="marker">The attribute type, or <see langword="null"/> when the compilation has none.</param>
    /// <returns>The shape's number, or -1 when the type has no such attribute.</returns>
    internal static int MarkedShape(ITypeSymbol type, INamedTypeSymbol? marker)
    {
        if (marker is null)
        {
            return -1;
        }

        // The attribute is allowed once on a class, so the first one found is the only one.
        foreach (var attribute in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, marker))
            {
                return AttributeArguments.Number(attribute.ConstructorArguments, 0, -1);
            }
        }

        return -1;
    }

    /// <summary>Gets whether a type is an element: it implements <c>IElement</c> or is marked to have it generated.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for an element.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsElement(ITypeSymbol type) => Implements(type, Element) || MarkedShape(type, Generated) >= 0;

    /// <summary>Gets whether a type is a panel: it implements <c>IPanel</c> or is marked as a panel to have it generated.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for a panel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsPanel(ITypeSymbol type) => Implements(type, Panel) || MarkedShape(type, Generated) == PanelShape;

    /// <summary>Gets whether a value of one type converts to another without a cast.</summary>
    /// <param name="from">The value's type.</param>
    /// <param name="to">The target type.</param>
    /// <returns><see langword="true"/> when it converts implicitly.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Converts(ITypeSymbol from, ITypeSymbol to) => Compilation.ClassifyCommonConversion(from, to).IsImplicit;

    /// <summary>Gets the value type of an <c>IObservable&lt;T&gt;</c> a type is or implements.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The value type, or <see langword="null"/> when the type is not observable.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ITypeSymbol? ObservedBy(ITypeSymbol type) => ArgumentOf(type, Observable);

    /// <summary>Gets the value type of an <c>IObserver&lt;T&gt;</c> a type is or implements.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The value type, or <see langword="null"/> when the type is not an observer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ITypeSymbol? ObserverOf(ITypeSymbol type) => ArgumentOf(type, Observer);

    /// <summary>Gets whether a property holds text people read, which a layout's translation reaches.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is marked with <c>DisplayText</c>.</returns>
    internal bool IsDisplayText(IPropertySymbol property)
    {
        // Against an older HyperPresentation without the attribute, DisplayText is null and no attribute matches it.
        foreach (var attribute in property.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, DisplayText))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a type reports changes to its properties.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>INotifyPropertyChanged</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Notifies(ITypeSymbol type) => Notifier is not null && Implements(type, Notifier);

    /// <summary>Gets whether a type is a command.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>ICommand</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsCommand(ITypeSymbol type) => Command is not null && Implements(type, Command);

    /// <summary>Gets the item type of an <c>IEnumerable&lt;T&gt;</c> a type is or implements.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The item type, or <see langword="null"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ITypeSymbol? ItemsOf(ITypeSymbol type) => type.SpecialType == SpecialType.System_String ? null : ArgumentOf(type, Sequence);

    /// <summary>Gets the type argument of a generic interface a type is or implements.</summary>
    /// <param name="type">The type.</param>
    /// <param name="generic">The generic interface.</param>
    /// <returns>The argument, or <see langword="null"/>.</returns>
    private static ITypeSymbol? ArgumentOf(ITypeSymbol type, INamedTypeSymbol? generic)
    {
        if (generic is null)
        {
            return null;
        }

        if (type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, generic))
        {
            return named.TypeArguments[0];
        }

        foreach (var face in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, generic))
            {
                return face.TypeArguments[0];
            }
        }

        return null;
    }
}
