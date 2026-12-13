// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>Writes a planned value as a C# expression over the values a call draws, adding the generators it draws from.</summary>
internal static class RecipeWriter
{
    /// <summary>The number of items a built sequence has room for; the shared value class takes up to this many.</summary>
    private const int BuiltItems = 3;

    /// <summary>The generator of a flag that is rarely set, for a value that is now and then missing.</summary>
    private const string Rarely = $"{TestingNames.FuzzValuesClass}.Rarely";

    /// <summary>The generator of how many of a built sequence's items it keeps.</summary>
    private const string BuiltCount = $"{TestingNames.FuzzValuesClass}.BuiltCount";

    /// <summary>Writes a value.</summary>
    /// <param name="recipe">The plan.</param>
    /// <param name="call">The call the value is drawn for.</param>
    /// <returns>The expression.</returns>
    internal static string Write(Recipe recipe, CallBuilder call) => recipe.Kind switch
    {
        RecipeKind.Supply or RecipeKind.Enumeration => call.Draw(recipe.Generator),
        RecipeKind.ScopedSupply => call.DrawScoped(recipe.Generator),
        RecipeKind.Nullable => $"({call.Draw(Rarely)} ? ({recipe.TypeName})null : ({recipe.TypeName})({Write(recipe.Parts[0], call)}))",
        RecipeKind.Sequence => Shaped(recipe, call.Draw($"{TestingNames.FuzzValuesClass}.ArrayOf({recipe.Parts[0].Generator})"), true),
        RecipeKind.BuiltSequence => Shaped(recipe, Built(recipe.Parts[0], call), false),
        RecipeKind.TextSpan => TextSpan(recipe, call),
        RecipeKind.Constructed => Constructed(recipe, call),
        _ => $"default({recipe.TypeName})",
    };

    /// <summary>Writes a value cast to its own type, so overloads resolve to the member planned for.</summary>
    /// <param name="recipe">The plan.</param>
    /// <param name="call">The call the value is drawn for.</param>
    /// <returns>The expression.</returns>
    internal static string WriteTyped(Recipe recipe, CallBuilder call) => $"({recipe.TypeName})({Write(recipe, call)})";

    /// <summary>Writes an array of a few items each built by the item's plan, of which a drawn number are kept.</summary>
    /// <param name="item">The item's plan.</param>
    /// <param name="call">The call the value is drawn for.</param>
    /// <returns>The array expression.</returns>
    private static string Built(Recipe item, CallBuilder call)
    {
        var count = call.Draw(BuiltCount);
        using var items = new PooledStringBuilder();
        _ = items.Append(TestingNames.FuzzValuesClass).Append(".Take(new ").Append(item.TypeName).Append("[] { ");
        for (var i = 0; i < BuiltItems; i++)
        {
            _ = items.Append(i == 0 ? string.Empty : ", ").Append(WriteTyped(item, call));
        }

        return items.Append(" }, ").Append(count).Append(')').ToStringAndReturn();
    }

    /// <summary>Writes a sequence made from an array.</summary>
    /// <param name="recipe">The plan.</param>
    /// <param name="items">The array expression.</param>
    /// <param name="mayBeNull">Whether the array may be null, which a list or set made from it then is too.</param>
    /// <returns>The expression.</returns>
    private static string Shaped(Recipe recipe, string items, bool mayBeNull)
    {
        var item = recipe.Parts[0].TypeName;
        return recipe.Shape switch
        {
            SequenceShape.Set => OrNull(items, $"new global::System.Collections.Generic.HashSet<{item}>({items})", mayBeNull),
            SequenceShape.List => OrNull(items, $"new global::System.Collections.Generic.List<{item}>({items})", mayBeNull),
            SequenceShape.Span => $"new global::System.Span<{item}>({items})",
            SequenceShape.ReadOnlySpan => $"new global::System.ReadOnlySpan<{item}>({items})",
            SequenceShape.Memory => $"new global::System.Memory<{item}>({items})",
            SequenceShape.ReadOnlyMemory => $"new global::System.ReadOnlyMemory<{item}>({items})",
            _ => items,
        };
    }

    /// <summary>Writes a collection made from an array, null when the array may be and is.</summary>
    /// <param name="items">The array expression, a drawn name when it may be null.</param>
    /// <param name="made">The collection expression.</param>
    /// <param name="mayBeNull">Whether the array may be null.</param>
    /// <returns>The expression.</returns>
    private static string OrNull(string items, string made, bool mayBeNull) => mayBeNull ? $"({items} == null ? null : {made})" : made;

    /// <summary>Writes a span or memory of characters over generated text.</summary>
    /// <param name="recipe">The plan.</param>
    /// <param name="call">The call the value is drawn for.</param>
    /// <returns>The expression.</returns>
    private static string TextSpan(Recipe recipe, CallBuilder call)
    {
        var text = call.Draw(recipe.Generator);
        return recipe.Shape == SequenceShape.ReadOnlyMemory
            ? $"global::System.MemoryExtensions.AsMemory({text})"
            : $"global::System.MemoryExtensions.AsSpan({text})";
    }

    /// <summary>Writes a value built from its constructor.</summary>
    /// <param name="recipe">The plan.</param>
    /// <param name="call">The call the value is drawn for.</param>
    /// <returns>The expression.</returns>
    private static string Constructed(Recipe recipe, CallBuilder call)
    {
        using var built = new PooledStringBuilder();
        _ = built.Append("new ").Append(recipe.TypeName).Append('(');
        for (var i = 0; i < recipe.Parts.Length; i++)
        {
            _ = built.Append(i == 0 ? string.Empty : ", ").Append(WriteTyped(recipe.Parts[i], call));
        }

        return built.Append(')').ToStringAndReturn();
    }
}
