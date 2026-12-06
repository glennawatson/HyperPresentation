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
    /// <param name="element">The element base type.</param>
    /// <param name="panel">The panel base type.</param>
    private KnownSymbols(Compilation compilation, INamedTypeSymbol element, INamedTypeSymbol panel)
    {
        Compilation = compilation;
        Element = element;
        Panel = panel;
        Observable = compilation.GetTypeByMetadataName("System.IObservable`1");
        Observer = compilation.GetTypeByMetadataName("System.IObserver`1");
        UserChanges = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Declarative.UserChangesAttribute");
        StringArray = compilation.CreateArrayTypeSymbol(compilation.GetSpecialType(SpecialType.System_String));
    }

    /// <summary>Gets the compilation.</summary>
    internal Compilation Compilation { get; }

    /// <summary>Gets the element base type.</summary>
    internal INamedTypeSymbol Element { get; }

    /// <summary>Gets the panel base type.</summary>
    internal INamedTypeSymbol Panel { get; }

    /// <summary>Gets <c>IObservable&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observable { get; }

    /// <summary>Gets <c>IObserver&lt;T&gt;</c>.</summary>
    internal INamedTypeSymbol? Observer { get; }

    /// <summary>Gets the attribute that names a property's signal of user changes.</summary>
    internal INamedTypeSymbol? UserChanges { get; }

    /// <summary>Gets <c>string[]</c>.</summary>
    internal IArrayTypeSymbol StringArray { get; }

    /// <summary>Looks the types up.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The types, or <see langword="null"/> when HyperPresentation.Controls is not referenced.</returns>
    internal static KnownSymbols? From(Compilation compilation)
    {
        var element = compilation.GetTypeByMetadataName($"{ElementsNamespace}Element");
        var panel = compilation.GetTypeByMetadataName($"{ElementsNamespace}Panel");
        return element is null || panel is null ? null : new KnownSymbols(compilation, element, panel);
    }

    /// <summary>Gets whether a type derives from another.</summary>
    /// <param name="type">The type.</param>
    /// <param name="baseType">The base type.</param>
    /// <returns><see langword="true"/> when it is or derives from it.</returns>
    internal static bool DerivesFrom(ITypeSymbol type, ITypeSymbol baseType)
    {
        for (var at = type; at is not null; at = at.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(at, baseType))
            {
                return true;
            }
        }

        return false;
    }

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
