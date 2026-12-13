// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// What one test class gives the generator to make values with: the generators it and the classes it names supply, the edge values
/// they list, the assemblies whose types may be built from their constructors, and the plans made so far. It lives for one read of
/// the class and never reaches the cached models.
/// </summary>
[DebuggerDisplay("FuzzContext: {Supplies.Count} supplies")]
internal sealed class FuzzContext
{
    /// <summary>Initializes a new instance of the <see cref="FuzzContext"/> class.</summary>
    /// <param name="scope">What each call opens and disposes, or <see langword="null"/>.</param>
    /// <param name="buildable">The assemblies whose types may be built from their constructors.</param>
    /// <param name="text">The string type, whose generator also gives spans of characters.</param>
    private FuzzContext(ITypeSymbol? scope, HashSet<IAssemblySymbol> buildable, ITypeSymbol text)
    {
        Scope = scope;
        Buildable = buildable;
        Text = text;
    }

    /// <summary>Gets what each call opens and disposes, or <see langword="null"/>.</summary>
    internal ITypeSymbol? Scope { get; }

    /// <summary>Gets the string type, whose generator also gives spans of characters.</summary>
    internal ITypeSymbol Text { get; }

    /// <summary>Gets the assemblies whose types may be built from their constructors.</summary>
    internal HashSet<IAssemblySymbol> Buildable { get; }

    /// <summary>Gets the generators supplied for each type, the test class's own first.</summary>
    internal Dictionary<ITypeSymbol, Supply> Supplies { get; } = [with(SymbolEqualityComparer.Default)];

    /// <summary>Gets the call that gives each type's edge values, fully qualified.</summary>
    internal Dictionary<ITypeSymbol, string> Edges { get; } = [with(SymbolEqualityComparer.Default)];

    /// <summary>Gets the plans made so far, by type, each array holding one per constructor depth left, set once tried.</summary>
    internal Dictionary<ITypeSymbol, PlanSlot[]> Plans { get; } = [with(SymbolEqualityComparer.Default)];

    /// <summary>Reads what a test class gives: its own generators, those of the classes it names, and the shared ones.</summary>
    /// <param name="owner">The test class.</param>
    /// <param name="compilation">The test project's compilation.</param>
    /// <param name="library">The library under test, whose types may always be built, or <see langword="null"/>.</param>
    /// <returns>The context.</returns>
    internal static FuzzContext Read(INamedTypeSymbol owner, Compilation compilation, IAssemblySymbol? library)
    {
        var scopes = Symbols.TypeArguments(owner, TestingNames.Scope);
        var buildable = new HashSet<IAssemblySymbol>(SymbolEqualityComparer.Default);
        if (library is not null)
        {
            _ = buildable.Add(library);
        }

        foreach (var marker in Symbols.TypeArguments(owner, TestingNames.BuildFrom))
        {
            _ = buildable.Add(marker.ContainingAssembly);
        }

        var context = new FuzzContext(scopes.Length > 0 ? scopes[0] : null, buildable, compilation.GetSpecialType(SpecialType.System_String));
        var gen = compilation.GetTypeByMetadataName(TestingNames.Gen);
        var func = compilation.GetTypeByMetadataName(TestingNames.Func);
        if (gen is null || func is null)
        {
            return context;
        }

        var kinds = new SupplyKinds(gen, func);
        context.AddSource(owner, true, kinds);
        foreach (var source in Symbols.TypeArguments(owner, TestingNames.ValuesFrom))
        {
            context.AddSource(source, false, kinds);
        }

        if (compilation.GetTypeByMetadataName(TestingNames.FuzzValues) is { } shared)
        {
            context.AddSource(shared, false, kinds);
        }

        return context;
    }

    /// <summary>Adds a class's static generators and edge value methods, keeping any type already supplied.</summary>
    /// <param name="source">The class.</param>
    /// <param name="own">Whether it is the test class itself, whose private members the generated part can reach.</param>
    /// <param name="kinds">The generator and function types.</param>
    private void AddSource(ITypeSymbol source, bool own, SupplyKinds kinds)
    {
        var owner = Symbols.Full(source);
        foreach (var member in source.GetMembers())
        {
            // A property's backing field is a static member too, but one C# cannot name.
            if (!member.IsStatic || !member.CanBeReferencedByName || (!own && member.DeclaredAccessibility == Accessibility.Private))
            {
                continue;
            }

            switch (member)
            {
                case IPropertySymbol { IsIndexer: false } property:
                {
                    AddSupply(property.Type, $"{owner}.{property.Name}", kinds);
                    break;
                }

                case IFieldSymbol field:
                {
                    AddSupply(field.Type, $"{owner}.{field.Name}", kinds);
                    break;
                }

                case IMethodSymbol { Parameters.Length: 0, ReturnType: IArrayTypeSymbol edges } method when Symbols.Attributes(method, TestingNames.EdgeValues).Length > 0:
                {
                    AddEdges(edges.ElementType, $"{owner}.{method.Name}()");
                    break;
                }

                default:
                {
                    break;
                }
            }
        }
    }

    /// <summary>Adds a generator for the type it makes, or for the type its makers make from the call's scope.</summary>
    /// <param name="type">The member's type.</param>
    /// <param name="expression">The member, fully qualified.</param>
    /// <param name="kinds">The generator and function types.</param>
    private void AddSupply(ITypeSymbol type, string expression, SupplyKinds kinds)
    {
        if (type is not INamedTypeSymbol named || !Symbols.SameDefinition(named, kinds.Gen))
        {
            return;
        }

        var made = named.TypeArguments[0];
        if (Scope is not null && made is INamedTypeSymbol maker && Symbols.SameDefinition(maker, kinds.Func)
            && SymbolEqualityComparer.Default.Equals(maker.TypeArguments[0], Scope))
        {
            AddFirst(maker.TypeArguments[1], new(expression, true));
            return;
        }

        AddFirst(made, new(expression, false));
    }

    /// <summary>Adds a supply unless the type already has one.</summary>
    /// <param name="type">The type.</param>
    /// <param name="supply">The supply.</param>
    private void AddFirst(ITypeSymbol type, Supply supply)
    {
        if (!Supplies.ContainsKey(type))
        {
            Supplies[type] = supply;
        }
    }

    /// <summary>Adds the call that gives a type's edge values unless the type already has one.</summary>
    /// <param name="type">The type.</param>
    /// <param name="call">The call, fully qualified.</param>
    private void AddEdges(ITypeSymbol type, string call)
    {
        if (!Edges.ContainsKey(type))
        {
            Edges[type] = call;
        }
    }
}
