// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Writes the calls a fuzz test makes on one kind of element: random calls to every public setter and method whose arguments can be
/// generated, and calls that put each argument through its edge values with the others at their most typical value.
/// </summary>
internal static class ElementCalls
{
    /// <summary>How far past an enumeration's values an undefined edge value lands, as the shared value class names it.</summary>
    private const string IndexLimit = $"{TestingNames.FuzzValuesClass}.IndexLimit";

    /// <summary>Gets the public instance methods and setters of an element type and the types it derives from, ordered by signature.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The members, without getters, disposal, generic methods and by-reference parameters.</returns>
    internal static IMethodSymbol[] Candidates(INamedTypeSymbol type)
    {
        var overridden = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        using var found = new ArrayBuilder<IMethodSymbol>();
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is not IMethodSymbol method || !IsCandidate(method) || overridden.Contains(method))
                {
                    continue;
                }

                found.Add(method);
                AddOverridden(method, overridden);
            }
        }

        var all = found.ToArray();
        var names = new string[all.Length];
        for (var i = 0; i < all.Length; i++)
        {
            names[i] = Symbols.Display(all[i]);
        }

        Array.Sort(names, all, StringComparer.Ordinal);
        return all;
    }

    /// <summary>Writes one member's generator of calls, made before or after the element joins a window.</summary>
    /// <param name="type">The element type.</param>
    /// <param name="method">The member.</param>
    /// <param name="arguments">The plans of its arguments.</param>
    /// <returns>The generator expression.</returns>
    internal static string Random(INamedTypeSymbol type, IMethodSymbol method, Recipe?[] arguments)
    {
        using var call = new CallBuilder();
        using var locals = new PooledStringBuilder();
        var late = call.Draw($"{TestingNames.GenClass}.Bool");
        var statement = MemberCalls.Invoke(method, arguments, $"(({Symbols.Full(type)})element)", call, locals);
        var result = $"new {TestingNames.ElementCall}({Symbols.Literal(Symbols.Display(method))}, new object[] {{ {call.Values()} }}, {late}, element => {{ {statement} }})";
        return call.Query(result, "            ");
    }

    /// <summary>Writes the statements that yield one member's edge calls.</summary>
    /// <param name="context">What the catalogue class gives.</param>
    /// <param name="type">The element type.</param>
    /// <param name="method">The member.</param>
    /// <param name="index">The member's place, which keeps its locals apart.</param>
    /// <param name="edges">The statements written so far.</param>
    internal static void Edges(FuzzContext context, INamedTypeSymbol type, IMethodSymbol method, int index, PooledStringBuilder edges)
    {
        var name = Symbols.Literal(Symbols.Display(method));
        var parameters = method.Parameters;
        var arrays = new string[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            arrays[i] = $"m{index}p{i}";
            _ = edges.Append("        var ").Append(arrays[i]).Append(" = ").Append(EdgeValues(context, parameters[i].Type)).Append(";\n");
        }

        if (parameters.IsEmpty)
        {
            _ = edges.Append("        yield return new ").Append(TestingNames.ElementCall).Append('(').Append(name).Append(", new object[0], false, element => { ")
                .Append(Invocation(type, method, [])).Append(" });\n");
            return;
        }

        for (var position = 0; position < parameters.Length; position++)
        {
            var values = new string[parameters.Length];
            for (var i = 0; i < values.Length; i++)
            {
                values[i] = i == position ? "edge" : $"{arrays[i]}[^1]";
            }

            _ = edges.Append("        foreach (var edge in ").Append(arrays[position]).Append(")\n        {\n")
                .Append("            yield return new ").Append(TestingNames.ElementCall).Append('(').Append(name).Append(", new object[] { ").Append(string.Join(", ", values))
                .Append(" }, false, element => { ").Append(Invocation(type, method, values)).Append(" });\n        }\n");
        }
    }

    /// <summary>Writes the null checks of an element type's settable text and list properties that do not take null.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The C# array expression.</returns>
    internal static string NullChecks(INamedTypeSymbol type)
    {
        using var checks = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = checks.Append("new ").Append(TestingNames.ElementNullCheck).Append("[]\n            {\n");
        foreach (var property in LayoutMembers.Properties(type))
        {
            if (!TakesNoNull(property))
            {
                continue;
            }

            var name = Symbols.Identifier(property.Name);
            _ = checks.Append("                new ").Append(TestingNames.ElementNullCheck).Append('(').Append(Symbols.Literal($"{property.ContainingType.Name}.{property.Name}"))
                .Append(", static () => { using var element = new ").Append(Symbols.Full(type)).Append("(); element.").Append(name).Append(" = null; return element.")
                .Append(name).Append(" is null; }),\n");
        }

        return checks.Append("            }").ToStringAndReturn();
    }

    /// <summary>Writes a call of a member on the element with written argument expressions, each cast to its parameter's type.</summary>
    /// <param name="type">The element type.</param>
    /// <param name="method">The member.</param>
    /// <param name="values">The argument expressions.</param>
    /// <returns>The statement.</returns>
    private static string Invocation(INamedTypeSymbol type, IMethodSymbol method, string[] values)
    {
        var target = $"(({Symbols.Full(type)})element)";
        var arguments = new string[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            arguments[i] = $"({Symbols.Full(method.Parameters[i].Type)})({values[i]})";
        }

        return MemberCalls.Statement(method, target, arguments);
    }

    /// <summary>
    /// Writes a type's edge values: those a test class lists, an enumeration's values outside it and its defined ones, or the default
    /// of any other type. The last value is the most typical, so a sweep leaves the element usable.
    /// </summary>
    /// <param name="context">What the catalogue class gives.</param>
    /// <param name="type">The type.</param>
    /// <returns>The array expression.</returns>
    private static string EdgeValues(FuzzContext context, ITypeSymbol type)
    {
        if (context.Edges.TryGetValue(type, out var listed))
        {
            return listed;
        }

        var name = Symbols.Full(type);
        if (type.TypeKind != TypeKind.Enum)
        {
            return $"new {name}[] {{ default({name}) }}";
        }

        using var values = new PooledStringBuilder();
        _ = values.Append("new ").Append(name).Append("[] { unchecked((").Append(name).Append(')').Append(IndexLimit).Append("), unchecked((").Append(name).Append(")(-")
            .Append(IndexLimit).Append("))");
        var defined = Symbols.EnumNamesByValue(type);
        for (var i = defined.Length - 1; i >= 0; i--)
        {
            _ = values.Append(", ").Append(name).Append('.').Append(Symbols.Identifier(defined[i]));
        }

        return values.Append(" }").ToStringAndReturn();
    }

    /// <summary>Gets whether a method is a public instance member a fuzz test calls on an element.</summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsCandidate(IMethodSymbol method)
    {
        if (method is not { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsGenericMethod: false } || method.Name == "Dispose"
            || method.MethodKind is not (MethodKind.Ordinary or MethodKind.PropertySet) || method.IsInitOnly)
        {
            return false;
        }

        foreach (var parameter in method.Parameters)
        {
            if (parameter.RefKind != RefKind.None)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Records the methods a method overrides, so the base declarations are not called twice.</summary>
    /// <param name="method">The method.</param>
    /// <param name="overridden">The overridden methods found so far.</param>
    private static void AddOverridden(IMethodSymbol method, HashSet<IMethodSymbol> overridden)
    {
        for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
        {
            _ = overridden.Add(current);
        }
    }

    /// <summary>Gets whether a property is a settable, readable text or list property whose type is not marked as taking null.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool TakesNoNull(IPropertySymbol property)
    {
        if (property.SetMethod is not { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false } setter
            || property.GetMethod is not { DeclaredAccessibility: Accessibility.Public } || !property.Type.IsReferenceType
            || property.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface, IsGenericType: false })
        {
            return false;
        }

        if (property.Type.NullableAnnotation == NullableAnnotation.Annotated)
        {
            return false;
        }

        foreach (var attribute in setter.Parameters[0].GetAttributes())
        {
            if (attribute.AttributeClass?.Name == "AllowNullAttribute")
            {
                return false;
            }
        }

        return true;
    }
}
