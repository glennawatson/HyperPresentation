// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Plans how a generated call makes a value of a type: from a supplied generator first, then as an enumeration, nullable value or
/// sequence of generated items, then from the type's widest public constructor, up to a set depth of constructors.
/// </summary>
internal static class Recipes
{
    /// <summary>How deep a value is built from the values of its constructor.</summary>
    internal const int MostDepth = 3;

    /// <summary>The display name of the read-only set interface.</summary>
    private const string ReadOnlySet = "System.Collections.Generic.IReadOnlySet<T>";

    /// <summary>The display name of the set interface.</summary>
    private const string Set = "System.Collections.Generic.ISet<T>";

    /// <summary>The display name of the list class.</summary>
    private const string List = "System.Collections.Generic.List<T>";

    /// <summary>Plans a value of a type.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The plan, or <see langword="null"/> when the type cannot be made.</returns>
    internal static Recipe? Plan(FuzzContext context, ITypeSymbol type, int depth)
    {
        if (!context.Plans.TryGetValue(type, out var slots))
        {
            slots = new PlanSlot[MostDepth + 1];
            context.Plans[type] = slots;
        }

        if (slots[depth].Tried)
        {
            return slots[depth].Recipe;
        }

        // Marked as tried before planning, so a type whose constructor takes itself ends instead of planning forever.
        slots[depth] = new(true, null);
        var recipe = Supplied(context, type) ?? Structural(context, type, depth) ?? Constructed(context, type, depth);
        slots[depth] = new(true, recipe);
        return recipe;
    }

    /// <summary>Plans a value from a supplied generator.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The type.</param>
    /// <returns>The plan, or <see langword="null"/> when nothing supplies the type.</returns>
    private static Recipe? Supplied(FuzzContext context, ITypeSymbol type) =>
        context.Supplies.TryGetValue(type, out var supply)
            ? new(supply.Scoped ? RecipeKind.ScopedSupply : RecipeKind.Supply, Symbols.Full(type), supply.Expression, SequenceShape.Array, [])
            : null;

    /// <summary>Plans an enumeration, a nullable value or a sequence.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The plan, or <see langword="null"/> when the type is none of those.</returns>
    private static Recipe? Structural(FuzzContext context, ITypeSymbol type, int depth)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            return Enumeration(type);
        }

        if (type is IArrayTypeSymbol { Rank: 1 } array)
        {
            return Sequence(context, type, array.ElementType, SequenceShape.Array, depth);
        }

        if (type is not INamedTypeSymbol { Arity: 1 } generic)
        {
            return null;
        }

        if (generic.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return Plan(context, generic.TypeArguments[0], depth) is { } inner ? new(RecipeKind.Nullable, Symbols.Full(type), string.Empty, SequenceShape.Array, [inner]) : null;
        }

        return ShapeOf(generic) is { } shape ? Items(context, generic, shape, depth) : null;
    }

    /// <summary>Plans a sequence's items, taking characters for a read-only span or memory from generated text.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The sequence type.</param>
    /// <param name="shape">The kind of sequence.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The plan, or <see langword="null"/> when its items cannot be drawn.</returns>
    private static Recipe? Items(FuzzContext context, INamedTypeSymbol type, SequenceShape shape, int depth)
    {
        var item = type.TypeArguments[0];
        return item.SpecialType == SpecialType.System_Char && shape is SequenceShape.ReadOnlySpan or SequenceShape.ReadOnlyMemory
            && context.Supplies.TryGetValue(context.Text, out var text) && !text.Scoped
            ? new(RecipeKind.TextSpan, Symbols.Full(type), text.Expression, shape, [])
            : Sequence(context, type, item, shape, depth);
    }

    /// <summary>Plans a sequence of items drawn from one generator.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The sequence type.</param>
    /// <param name="item">The item type.</param>
    /// <param name="shape">The kind of sequence.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The plan, or <see langword="null"/> when the items cannot be drawn from one generator.</returns>
    private static Recipe? Sequence(FuzzContext context, ITypeSymbol type, ITypeSymbol item, SequenceShape shape, int depth)
    {
        // Drawn items come from one generator; any other item, unless it lives only on the stack, is built a few times over.
        var items = Plan(context, item, depth);
        if (items is null || (!items.IsDrawn && item.IsRefLikeType))
        {
            return null;
        }

        return new(items.IsDrawn ? RecipeKind.Sequence : RecipeKind.BuiltSequence, Symbols.Full(type), string.Empty, shape, [items]);
    }

    /// <summary>Gets the kind of sequence a generic type is, if it is one an array can make.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    private static SequenceShape? ShapeOf(INamedTypeSymbol type)
    {
        switch (type.OriginalDefinition.SpecialType)
        {
            case SpecialType.System_Collections_Generic_IEnumerable_T:
            case SpecialType.System_Collections_Generic_IList_T:
            case SpecialType.System_Collections_Generic_ICollection_T:
            case SpecialType.System_Collections_Generic_IReadOnlyList_T:
            case SpecialType.System_Collections_Generic_IReadOnlyCollection_T:
            {
                return SequenceShape.Interface;
            }

            default:
            {
                return MemoryShapeOf(type);
            }
        }
    }

    /// <summary>Gets the kind of span, memory or set a generic type is.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    private static SequenceShape? MemoryShapeOf(INamedTypeSymbol type)
    {
        var definition = type.OriginalDefinition;
        return Symbols.IsSystem(definition, definition.MetadataName) ? SystemShapeOf(definition.MetadataName) : CollectionShapeOf(definition.ToDisplayString());
    }

    /// <summary>Gets the kind of span or memory a <c>System</c> type is.</summary>
    /// <param name="metadataName">The type's metadata name.</param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    private static SequenceShape? SystemShapeOf(string metadataName) => metadataName switch
    {
        "Span`1" => SequenceShape.Span,
        "ReadOnlySpan`1" => SequenceShape.ReadOnlySpan,
        "Memory`1" => SequenceShape.Memory,
        "ReadOnlyMemory`1" => SequenceShape.ReadOnlyMemory,
        _ => null,
    };

    /// <summary>Gets the kind of set or list a collection type is.</summary>
    /// <param name="displayName">The type's display name.</param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    private static SequenceShape? CollectionShapeOf(string displayName) => displayName switch
    {
        ReadOnlySet or Set => SequenceShape.Set,
        List => SequenceShape.List,
        _ => null,
    };

    /// <summary>Plans an enumeration's values: its defined ones, and now and then one it does not define.</summary>
    /// <param name="type">The enumeration.</param>
    /// <returns>The plan.</returns>
    private static Recipe Enumeration(ITypeSymbol type)
    {
        var name = Symbols.Full(type);
        using var members = new PooledStringBuilder();
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { HasConstantValue: true } field)
            {
                _ = members.Append(members.Length == 0 ? string.Empty : ", ").Append(name).Append('.').Append(Symbols.Identifier(field.Name));
            }
        }

        var generator = $"{TestingNames.FuzzValuesClass}.Enumeration<{name}>(new {name}[] {{ {members.ToStringAndReturn()} }}, static value => unchecked(({name})value))";
        return new(RecipeKind.Enumeration, name, generator, SequenceShape.Array, []);
    }

    /// <summary>Plans a value built from the type's widest public constructor, a value type with none taking its default.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The plan, or <see langword="null"/> when the type cannot be built.</returns>
    private static Recipe? Constructed(FuzzContext context, ITypeSymbol type, int depth)
    {
        if (depth == 0 || type is not INamedTypeSymbol named || !IsBuildable(context, named))
        {
            return null;
        }

        if (Widest(named) is not { } constructor)
        {
            return named.IsValueType ? new(RecipeKind.Default, Symbols.Full(type), string.Empty, SequenceShape.Array, []) : null;
        }

        return Arguments(context, constructor, depth - 1) is { } arguments
            ? new(RecipeKind.Constructed, Symbols.Full(type), string.Empty, SequenceShape.Array, arguments)
            : null;
    }

    /// <summary>Gets whether a type is a class or struct of a buildable assembly that can be named without type arguments.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it can be built.</returns>
    private static bool IsBuildable(FuzzContext context, INamedTypeSymbol type) =>
        type is { IsAbstract: false, IsStatic: false, TypeKind: TypeKind.Class or TypeKind.Struct }
        && context.Buildable.Contains(type.ContainingAssembly)
        && !Symbols.HasTypeParameters(type);

    /// <summary>Plans a constructor's arguments, none of which may be passed by writable reference.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="constructor">The constructor.</param>
    /// <param name="depth">How many more constructors deep the arguments may be built.</param>
    /// <returns>The plans, or <see langword="null"/> when one cannot be made.</returns>
    private static Recipe[]? Arguments(FuzzContext context, IMethodSymbol constructor, int depth)
    {
        using var arguments = new ArrayBuilder<Recipe>();
        foreach (var parameter in constructor.Parameters)
        {
            if (parameter.RefKind is RefKind.Ref or RefKind.Out or RefKind.RefReadOnlyParameter || Plan(context, parameter.Type, depth) is not { } argument)
            {
                return null;
            }

            arguments.Add(argument);
        }

        return arguments.ToArray();
    }

    /// <summary>Finds a type's public constructor with the most parameters, leaving out a value type's implicit one.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The constructor, or <see langword="null"/> when it has no public one.</returns>
    private static IMethodSymbol? Widest(INamedTypeSymbol type)
    {
        IMethodSymbol? widest = null;
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility != Accessibility.Public || (type.IsValueType && constructor.IsImplicitlyDeclared))
            {
                continue;
            }

            if (widest is null || constructor.Parameters.Length > widest.Parameters.Length)
            {
                widest = constructor;
            }
        }

        return widest;
    }
}
