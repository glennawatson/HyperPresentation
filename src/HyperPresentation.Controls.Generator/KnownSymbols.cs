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

    /// <summary>Initializes a new instance of the <see cref="KnownSymbols"/> class.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="element">The element interface.</param>
    /// <param name="panel">The panel interface.</param>
    private KnownSymbols(Compilation compilation, INamedTypeSymbol element, INamedTypeSymbol panel)
    {
        Compilation = compilation;
        Element = element;
        Panel = panel;
        Observable = compilation.GetTypeByMetadataName("System.IObservable`1");
        Observer = compilation.GetTypeByMetadataName("System.IObserver`1");
        TextRows = compilation.GetTypeByMetadataName($"{ElementsNamespace}ITextRows");
        TreeRows = compilation.GetTypeByMetadataName($"{ElementsNamespace}ITreeRows");
        ExpandableRows = compilation.GetTypeByMetadataName($"{ElementsNamespace}IExpandableRows");
        ActivatableRows = compilation.GetTypeByMetadataName($"{ElementsNamespace}IActivatableRows");
        ComposedControl = compilation.GetTypeByMetadataName($"{ElementsNamespace}IComposedControl");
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

    /// <summary>Gets <c>IObservable&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observable { get; }

    /// <summary>Gets <c>IObserver&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observer { get; }

    /// <summary>Gets <c>ITextRows</c>, which an element implements to take <c>itemList</c>.</summary>
    internal INamedTypeSymbol? TextRows { get; }

    /// <summary>Gets <c>ITreeRows</c>, which an element implements to take <c>itemTree</c>.</summary>
    internal INamedTypeSymbol? TreeRows { get; }

    /// <summary>Gets <c>IExpandableRows</c>, which an element implements to have an <c>itemTree</c> open and close its nodes.</summary>
    internal INamedTypeSymbol? ExpandableRows { get; }

    /// <summary>Gets <c>IActivatableRows</c>, which an element implements to take <c>activated</c> in an <c>itemList</c>.</summary>
    internal INamedTypeSymbol? ActivatableRows { get; }

    /// <summary>Gets <c>IComposedControl</c>, a panel a layout puts nothing in.</summary>
    internal INamedTypeSymbol? ComposedControl { get; }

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
    /// <param name="face">The interface, or <see langword="null"/> for one that is not referenced, which nothing implements.</param>
    /// <returns><see langword="true"/> when it is or implements it.</returns>
    internal static bool Implements(ITypeSymbol type, ITypeSymbol? face)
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

    /// <summary>Gets the property of the part of a control that takes the children a layout gives it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The property, or empty when the control names none.</returns>
    internal static string ContentPartOf(ITypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass!.Name == "ContentElementAttribute" && attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string property)
            {
                return property;
            }
        }

        return string.Empty;
    }

    /// <summary>Gets whether a type is an element: it implements <c>IElement</c> or lists <c>IGenerated</c> to have it generated.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for an element.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsElement(ITypeSymbol type) => Implements(type, Element) || GeneratedShapes.Of(type) != GeneratedShapes.None;

    /// <summary>Gets whether a type is a panel: it implements <c>IPanel</c>, whether or not its members are generated.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for a panel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsPanel(ITypeSymbol type) => Implements(type, Panel);

    /// <summary>Gets whether a layout puts elements in a type: it is a panel whose children are not all parts of its own.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for a panel that is not an <c>IComposedControl</c>.</returns>
    internal bool TakesChildren(ITypeSymbol type) => IsPanel(type) && !Implements(type, ComposedControl);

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

    /// <summary>Gets whether a type reports changes to its properties.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>INotifyPropertyChanged</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Notifies(ITypeSymbol type) => Notifier is not null && Implements(type, Notifier);

    /// <summary>Gets whether a type shows rows of text a layout's <c>itemList</c> can fill.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>ITextRows</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool ShowsRows(ITypeSymbol type) => TextRows is not null && Implements(type, TextRows);

    /// <summary>Gets whether a type shows a tree a layout's <c>itemTree</c> can fill.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>ITreeRows</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool ShowsTree(ITypeSymbol type) => TreeRows is not null && Implements(type, TreeRows);

    /// <summary>Gets whether a type shows a tree whose nodes open and close.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>IExpandableRows</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool OpensNodes(ITypeSymbol type) => ExpandableRows is not null && Implements(type, ExpandableRows);

    /// <summary>Gets whether a type shows rows the user can open, which an <c>itemList</c> can run a command for.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it implements <c>IActivatableRows</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool OpensRows(ITypeSymbol type) => ActivatableRows is not null && Implements(type, ActivatableRows);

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
