// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Reads a library's public API for a fuzz class: every public static method of its static classes and every public member of the
/// values that can be made, written as generated calls, with what is left unfuzzed and which explanations are stale.
/// </summary>
internal static class PublicApiReader
{
    /// <summary>The indent of the statements inside a generated call.</summary>
    private const string Indent = "            ";

    /// <summary>Reads a fuzz class.</summary>
    /// <param name="source">The class and its attribute.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The model, or <see langword="null"/> when the attribute names no type.</returns>
    internal static PublicApiModel? Read(GeneratorAttributeSyntaxContext source, CancellationToken cancellationToken)
    {
        if (source.TargetSymbol is not INamedTypeSymbol owner || Marker(source.Attributes) is not { } marker)
        {
            return null;
        }

        var library = marker.ContainingAssembly;
        var context = FuzzContext.Read(owner, source.SemanticModel.Compilation, library);
        var rules = PublicApiRules.Read(owner);
        var exported = Symbols.Exported(library, cancellationToken);
        var helpers = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var values = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var type in exported)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = type.IsStatic ? helpers.Add(type) : IsValue(context, rules, type) && values.Add(type);
        }

        using var calls = new ArrayBuilder<string>();
        using var unfuzzed = new ArrayBuilder<string>();
        var names = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (var type in exported)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (helpers.Contains(type) || values.Contains(type))
            {
                AddMembers(new(context, rules, calls, unfuzzed, names), type, helpers.Contains(type));
            }
        }

        return new(
            owner.ContainingNamespace.IsGlobalNamespace ? string.Empty : owner.ContainingNamespace.ToDisplayString(),
            owner.Name,
            calls.ToArray(),
            unfuzzed.ToArray(),
            Stale(rules, names),
            UnfuzzedTypes(rules, exported, helpers, values),
            StaleTypes(rules, exported, helpers, values),
            helpers.Count + values.Count);
    }

    /// <summary>Gets the type an attribute names first.</summary>
    /// <param name="attributes">The attributes that matched.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    internal static ITypeSymbol? Marker(System.Collections.Immutable.ImmutableArray<AttributeData> attributes) =>
        attributes.IsEmpty ? null : Symbols.TypeArgument(attributes[0], 0);

    /// <summary>
    /// Gets whether a type's members are fuzzed on values of it: a class or struct with code that can be made, not owned by another
    /// test, not disposable and not an exception.
    /// </summary>
    /// <param name="context">What the fuzz class gives.</param>
    /// <param name="rules">What other tests cover.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it is a value.</returns>
    private static bool IsValue(FuzzContext context, PublicApiRules rules, INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false }
        && !Symbols.IsGenericAnywhere(type)
        && !Symbols.HasNoCode(type)
        && !Symbols.IsAssignableToAny(type, rules.Owned)
        && !IsDisposable(type)
        && !Symbols.DerivesFromSystem(type, "Exception")
        && Recipes.Plan(context, type, Recipes.MostDepth) is not null;

    /// <summary>Gets whether a type implements <see cref="System.IDisposable"/>.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsDisposable(INamedTypeSymbol type)
    {
        foreach (var face in type.AllInterfaces)
        {
            if (face.SpecialType == SpecialType.System_IDisposable)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds a type's members: a static class's public static methods, or a value's public methods and getters.</summary>
    /// <param name="survey">What the read collects.</param>
    /// <param name="type">The type.</param>
    /// <param name="helper">Whether it is a static class.</param>
    private static void AddMembers(PublicApiSurvey survey, INamedTypeSymbol type, bool helper)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is IMethodSymbol method && IsCandidate(method, helper))
            {
                AddMember(survey, method);
            }
        }
    }

    /// <summary>Gets whether a method is one of the members fuzzed on its type.</summary>
    /// <param name="method">The method.</param>
    /// <param name="helper">Whether its type is a static class.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsCandidate(IMethodSymbol method, bool helper)
    {
        // A record's clone method is public but has a name C# cannot write, as does any other member the compiler makes.
        if (method.DeclaredAccessibility != Accessibility.Public || method.IsImplicitlyDeclared || !IsNamed(method))
        {
            return false;
        }

        return helper
            ? method is { IsStatic: true, MethodKind: MethodKind.Ordinary }
            : method.MethodKind is MethodKind.Ordinary or MethodKind.PropertyGet && method.Name is not ("Equals" or "GetHashCode" or "ToString");
    }

    /// <summary>Gets whether C# can name a method, or the property an accessor belongs to.</summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool IsNamed(IMethodSymbol method) =>
        method.MethodKind == MethodKind.Ordinary ? method.CanBeReferencedByName : method.AssociatedSymbol is { CanBeReferencedByName: true };

    /// <summary>Adds one member: as a call, as unfuzzed, or not at all when another test supplies it or explains it.</summary>
    /// <param name="survey">What the read collects.</param>
    /// <param name="method">The member.</param>
    private static void AddMember(PublicApiSurvey survey, IMethodSymbol method)
    {
        var name = $"{method.ContainingType.MetadataName}.{method.Name}";
        _ = survey.Names.Add(name);
        if (TakesSupplied(method, survey.Rules.Supplied) || survey.Rules.Explained.Contains(name))
        {
            return;
        }

        if (Write(survey.Context, method) is { } call)
        {
            survey.Calls.Add(call);
            return;
        }

        survey.Unfuzzed.Add(Symbols.Display(method));
    }

    /// <summary>Gets whether a member takes a value only another test supplies.</summary>
    /// <param name="method">The member.</param>
    /// <param name="supplied">The parameter types only another test supplies.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TakesSupplied(IMethodSymbol method, ITypeSymbol[] supplied)
    {
        foreach (var parameter in method.Parameters)
        {
            if (Symbols.IsAssignableToAny(parameter.Type, supplied))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a member's generator of calls, each on a generated value with generated arguments inside the call's scope.</summary>
    /// <param name="context">What the fuzz class gives.</param>
    /// <param name="method">The member.</param>
    /// <returns>The generator expression, or <see langword="null"/> when a value or argument cannot be made.</returns>
    private static string? Write(FuzzContext context, IMethodSymbol method)
    {
        Recipe? receiver = null;
        if (Symbols.HasTypeParameters(method.ContainingType) || MemberCalls.PlanArguments(context, method, Recipes.MostDepth) is not { } arguments
            || (!method.IsStatic && (receiver = Recipes.Plan(context, method.ContainingType, Recipes.MostDepth)) is null))
        {
            return null;
        }

        using var call = new CallBuilder();
        using var body = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        var target = Symbols.Full(method.ContainingType);
        if (receiver is not null)
        {
            _ = body.Append("var target = ").Append(RecipeWriter.WriteTyped(receiver, call)).Append(";\n");
            if (method.ContainingType.IsReferenceType)
            {
                _ = body.Append("if (target is null)\n{\n    return;\n}\n");
            }

            target = "target";
        }

        var statement = MemberCalls.Invoke(method, arguments, target, call, body);
        _ = body.Append(statement).Append('\n');
        var scope = call.UsesScope && context.Scope is { } opened ? $"using var scope = new {Symbols.Full(opened)}();\n" : string.Empty;
        var lines = $"{scope}{body.ToStringAndReturn()}".TrimEnd('\n').Replace("\n", $"\n{Indent}");
        var result = $"new {TestingNames.FuzzCall}({Symbols.Literal(Symbols.Display(method))}, new object[] {{ {call.Values()} }}, () =>\n        {{\n{Indent}{lines}\n        }})";
        return call.Query(result, "        ");
    }

    /// <summary>Lists the explained names that match no member.</summary>
    /// <param name="rules">What other tests cover.</param>
    /// <param name="names">Every member's name.</param>
    /// <returns>The stale names.</returns>
    private static string[] Stale(PublicApiRules rules, HashSet<string> names)
    {
        using var stale = new ArrayBuilder<string>();
        foreach (var name in rules.Explained)
        {
            if (!names.Contains(name))
            {
                stale.Add(name);
            }
        }

        var all = stale.ToArray();
        System.Array.Sort(all, System.StringComparer.Ordinal);
        return all;
    }

    /// <summary>Lists the public types with code fuzzed neither here nor by another test.</summary>
    /// <param name="rules">What other tests cover.</param>
    /// <param name="exported">The library's public types.</param>
    /// <param name="helpers">The static classes fuzzed here.</param>
    /// <param name="values">The values fuzzed here.</param>
    /// <returns>The types, by full name.</returns>
    private static string[] UnfuzzedTypes(PublicApiRules rules, INamedTypeSymbol[] exported, HashSet<INamedTypeSymbol> helpers, HashSet<INamedTypeSymbol> values)
    {
        using var types = new ArrayBuilder<string>();
        foreach (var type in exported)
        {
            if (type.TypeKind is not (TypeKind.Enum or TypeKind.Interface) && !Symbols.HasNoCode(type) && !Symbols.IsAssignableToAny(type, rules.Owned)
                && !helpers.Contains(type) && !values.Contains(type) && !Symbols.ContainsDefinition(rules.FuzzedElsewhere, type))
            {
                types.Add(type.ToDisplayString());
            }
        }

        return types.ToArray();
    }

    /// <summary>Lists the types named as fuzzed elsewhere that are fuzzed here or that the library no longer exports.</summary>
    /// <param name="rules">What other tests cover.</param>
    /// <param name="exported">The library's public types.</param>
    /// <param name="helpers">The static classes fuzzed here.</param>
    /// <param name="values">The values fuzzed here.</param>
    /// <returns>The stale types, by full name.</returns>
    private static string[] StaleTypes(PublicApiRules rules, INamedTypeSymbol[] exported, HashSet<INamedTypeSymbol> helpers, HashSet<INamedTypeSymbol> values)
    {
        using var stale = new ArrayBuilder<string>();
        foreach (var type in rules.FuzzedElsewhere)
        {
            var definition = type.OriginalDefinition as INamedTypeSymbol;
            if (definition is null || !System.Array.Exists(exported, candidate => SymbolEqualityComparer.Default.Equals(candidate, definition))
                || helpers.Contains(definition) || values.Contains(definition))
            {
                stale.Add(type.ToDisplayString());
            }
        }

        return stale.ToArray();
    }
}
