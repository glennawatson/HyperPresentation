// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Reads every kind of element a library offers for a catalogue class: how to make it, the calls a fuzz test makes on it, the null
/// checks of its properties, the members a layout can set, and the marker attribute it carries.
/// </summary>
internal static class ElementCatalogueReader
{
    /// <summary>Reads a catalogue class.</summary>
    /// <param name="source">The class and its attribute.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The model, or <see langword="null"/> when the attribute names no types.</returns>
    internal static ElementCatalogueModel? Read(GeneratorAttributeSyntaxContext source, CancellationToken cancellationToken)
    {
        if (source.TargetSymbol is not INamedTypeSymbol owner || PublicApiReader.Marker(source.Attributes) is not { } element
            || Symbols.TypeArgument(source.Attributes[0], 1) is not { } marker)
        {
            return null;
        }

        var compilation = source.SemanticModel.Compilation;
        var context = FuzzContext.Read(owner, compilation, null);
        var notGenerated = Symbols.TypeArguments(owner, TestingNames.NotGenerated);
        var ungenerated = new SortedSet<string>(StringComparer.Ordinal);
        using var entries = new ArrayBuilder<string>();
        using var calls = new ArrayBuilder<string>();
        using var edges = new ArrayBuilder<string>();
        foreach (var type in Symbols.Exported(element.ContainingAssembly, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsMakeable(type, element))
            {
                continue;
            }

            var index = entries.Count.ToString(CultureInfo.InvariantCulture);
            entries.Add(Entry(type, marker, index));
            calls.Add(Calls(context, type, notGenerated, ungenerated));
            edges.Add(Edges(context, type));
        }

        var names = new string[ungenerated.Count];
        ungenerated.CopyTo(names);
        return new(
            owner.ContainingNamespace.IsGlobalNamespace ? string.Empty : owner.ContainingNamespace.ToDisplayString(),
            owner.Name,
            Symbols.Full(element),
            entries.ToArray(),
            calls.ToArray(),
            edges.ToArray(),
            Disposable(compilation, element, cancellationToken),
            names);
    }

    /// <summary>Gets whether a type is an element a test can make without arguments.</summary>
    /// <param name="type">The type.</param>
    /// <param name="element">The element interface.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsMakeable(INamedTypeSymbol type, ITypeSymbol element)
    {
        if (type is not { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false } || Symbols.IsGenericAnywhere(type) || !Symbols.IsAssignableTo(type, element))
        {
            return false;
        }

        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor is { DeclaredAccessibility: Accessibility.Public, Parameters.Length: 0 })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes an element kind's construction.</summary>
    /// <param name="type">The element type.</param>
    /// <param name="marker">The marker attribute whose copy the kind carries.</param>
    /// <param name="index">The kind's place, naming its call methods.</param>
    /// <returns>The C# expression.</returns>
    private static string Entry(INamedTypeSymbol type, ITypeSymbol marker, string index) =>
        $"new {TestingNames.ElementKind}({Symbols.Literal(type.Name)}, {Symbols.Literal(type.GetDocumentationCommentId() ?? string.Empty)}, "
        + $"static () => new {Symbols.Full(type)}(), Calls{index}(), EdgeCalls{index},\n            {ElementCalls.NullChecks(type)},\n            "
        + $"{LayoutMembers.Write(type)},\n            {Marker(type, marker)})";

    /// <summary>Writes a copy of the marker attribute an element type carries.</summary>
    /// <param name="type">The element type.</param>
    /// <param name="marker">The marker attribute.</param>
    /// <returns>The C# construction, or <c>null</c> when the type carries none.</returns>
    private static string Marker(INamedTypeSymbol type, ITypeSymbol marker)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is not { } kind || !SymbolEqualityComparer.Default.Equals(kind, marker))
            {
                continue;
            }

            var arguments = new string[attribute.ConstructorArguments.Length];
            for (var i = 0; i < arguments.Length; i++)
            {
                arguments[i] = Constant(attribute.ConstructorArguments[i]);
            }

            return $"new {Symbols.Full(marker)}({string.Join(", ", arguments)})";
        }

        return "null";
    }

    /// <summary>Writes an attribute argument as C#.</summary>
    /// <param name="constant">The argument.</param>
    /// <returns>The expression.</returns>
    private static string Constant(TypedConstant constant) => constant.Value switch
    {
        _ when constant.Kind == TypedConstantKind.Enum && constant.Type is { } type => $"({Symbols.Full(type)})({Convert.ToString(constant.Value, CultureInfo.InvariantCulture)})",
        string text => Symbols.Literal(text),
        bool flag => flag ? "true" : "false",
        ITypeSymbol type => $"typeof({Symbols.Full(type)})",
        null => "null",
        _ => Convert.ToString(constant.Value, CultureInfo.InvariantCulture) ?? "null",
    };

    /// <summary>Writes an element kind's generator of random calls, recording the parameter types no generator makes.</summary>
    /// <param name="context">What the catalogue class gives.</param>
    /// <param name="type">The element type.</param>
    /// <param name="notGenerated">The parameter types no generator is expected to make.</param>
    /// <param name="ungenerated">The unexpected parameter types found so far.</param>
    /// <returns>The generator expression.</returns>
    private static string Calls(FuzzContext context, INamedTypeSymbol type, ITypeSymbol[] notGenerated, SortedSet<string> ungenerated)
    {
        using var members = new ArrayBuilder<string>();
        foreach (var method in ElementCalls.Candidates(type))
        {
            if (MemberCalls.PlanArguments(context, method, 0) is { } arguments)
            {
                members.Add(ElementCalls.Random(type, method, arguments));
                continue;
            }

            foreach (var parameter in method.Parameters)
            {
                if (Recipes.Plan(context, parameter.Type, 0) is null && !Symbols.ContainsDefinition(notGenerated, parameter.Type))
                {
                    _ = ungenerated.Add(parameter.Type.ToDisplayString());
                }
            }
        }

        if (members.Count == 0)
        {
            return $"{TestingNames.GenClass}.Const(new {TestingNames.ElementCall}(\"nothing\", new object[0], false, static _ => {{ }}))";
        }

        using var choice = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = choice.Append(TestingNames.GenClass).Append(".OneOf<").Append(TestingNames.ElementCall).Append(">(new ").Append(TestingNames.GenInterface).Append('<')
            .Append(TestingNames.ElementCall).Append(">[]\n        {\n");
        foreach (var member in members.WrittenSpan)
        {
            _ = choice.Append("            ").Append(member).Append(",\n");
        }

        return choice.Append("        })").ToStringAndReturn();
    }

    /// <summary>Writes the statements of an element kind's edge call iterator.</summary>
    /// <param name="context">What the catalogue class gives.</param>
    /// <param name="type">The element type.</param>
    /// <returns>The statements.</returns>
    private static string Edges(FuzzContext context, INamedTypeSymbol type)
    {
        using var edges = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        var index = 0;
        foreach (var method in ElementCalls.Candidates(type))
        {
            if (MemberCalls.PlanArguments(context, method, 0) is null)
            {
                continue;
            }

            ElementCalls.Edges(context, type, method, index, edges);
            index++;
        }

        return edges.Append("        yield break;\n").ToStringAndReturn();
    }

    /// <summary>Lists every element type the test project can make without arguments, internal ones included.</summary>
    /// <param name="compilation">The test project's compilation.</param>
    /// <param name="element">The element interface.</param>
    /// <param name="cancellationToken">Stops the walk.</param>
    /// <returns>The types, fully qualified.</returns>
    private static string[] Disposable(Compilation compilation, ITypeSymbol element, CancellationToken cancellationToken)
    {
        using var types = new ArrayBuilder<string>();
        foreach (var type in Symbols.All(element.ContainingAssembly, cancellationToken))
        {
            if (IsMakeable(type, element) && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
            {
                types.Add(Symbols.Full(type));
            }
        }

        return types.ToArray();
    }
}
