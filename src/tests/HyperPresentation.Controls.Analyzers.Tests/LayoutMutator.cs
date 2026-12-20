// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Changes a seed project the way a developer's mistakes would: its layout's shape and text, its C# and its settings.</summary>
internal static class LayoutMutator
{
    /// <summary>The longest run of text cut or copied.</summary>
    private const int LongestRun = 24;

    /// <summary>The layout's class name, which changes keep to names layouts use: a toolkit type's name would hide the type.</summary>
    private const string ClassKey = "class";

    /// <summary>One in this many values is any value rather than one the property is given.</summary>
    private const int OneInHowManyIsAny = 4;

    /// <summary>One in this many of those is junk rather than a value from the seeds.</summary>
    private const int OneInHowManyIsJunk = 2;

    /// <summary>The characters inserted into a layout's text.</summary>
    private const string Punctuation = "{}[],:\"x0. -\\é€﻿";

    /// <summary>Writes layouts with their characters as they are, so positions after them are counted in the file's own encoding.</summary>
    private static readonly JsonSerializerOptions Unescaped = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The values any property may be given besides those the seeds use.</summary>
    private static readonly string[] Junk =
    [
        "null", "true", "false", "0", "-1", "1.5", "1e400", "\"\"", "\"x\"", "\"{\"", "{}", "[]", "[1]", "\"Missing.Path\"", "{\"bind\":\"\"}",
        "{\"bind\":\"Missing\"}", "{\"bind\":\"Title\",\"mode\":\"twoWay\"}", "{\"translate\":\"x\"}", "\"é€😀\"",
    ];

    /// <summary>The translation methods a project may name.</summary>
    private static readonly string?[] Translations = [null, string.Empty, "Sample.Texts.Watch", "Sample.Texts.Missing", "Sample.Model", "Missing", "."];

    /// <summary>The paths a layout file may have.</summary>
    private static readonly string[] Paths = ["/project/Views/View.ui.json", "/project/A.ui.json", "/project/B.ui.json", "/project/notes.txt", "View.ui.json"];

    /// <summary>Applies changes to a seed in turn.</summary>
    /// <param name="seed">The seed.</param>
    /// <param name="mutations">The changes.</param>
    /// <param name="seeds">The seeds, whose names and values changes draw from.</param>
    /// <returns>The changed project.</returns>
    internal static LayoutSeed Apply(LayoutSeed seed, ReadOnlySpan<Mutation> mutations, LayoutSeeds seeds)
    {
        foreach (var mutation in mutations)
        {
            seed = Apply(seed, mutation, seeds);
        }

        return seed;
    }

    /// <summary>Applies one change.</summary>
    /// <param name="seed">The project.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    /// <returns>The changed project.</returns>
    private static LayoutSeed Apply(LayoutSeed seed, Mutation mutation, LayoutSeeds seeds) => mutation.Kind switch
    {
        MutationKind.CutSource => CutSource(seed, mutation),
        MutationKind.OtherSources => seed with { Sources = seeds.Seeds[mutation.Value % seeds.Seeds.Length].Sources },
        MutationKind.Translate => seed with { Translate = Translations[mutation.Value % Translations.Length] },
        MutationKind.AddFile => AddFiles(seed, seeds.Seeds[mutation.Value % seeds.Seeds.Length]),
        _ => seed.Files.IsEmpty ? seed : ChangeFile(seed, mutation, seeds),
    };

    /// <summary>Adds another project's layouts beside this one's, under paths of their own.</summary>
    /// <param name="seed">The project.</param>
    /// <param name="other">The project whose files are added.</param>
    /// <returns>The changed project.</returns>
    private static LayoutSeed AddFiles(LayoutSeed seed, LayoutSeed other)
    {
        var files = seed.Files;
        foreach (var file in other.Files)
        {
            files = files.Add(file with { Path = $"/project/Added/{files.Length}.ui.json" });
        }

        return seed with { Files = files };
    }

    /// <summary>Changes one of the project's files.</summary>
    /// <param name="seed">The project.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    /// <returns>The changed project.</returns>
    private static LayoutSeed ChangeFile(LayoutSeed seed, Mutation mutation, LayoutSeeds seeds)
    {
        var index = mutation.File % seed.Files.Length;
        var file = seed.Files[index];
        var changed = mutation.Kind switch
        {
            MutationKind.Rename => file with { Path = Paths[mutation.Value % Paths.Length] },
            MutationKind.CutText or MutationKind.CopyText or MutationKind.InsertText => file with { Text = ChangeText(file.Text ?? string.Empty, mutation) },
            MutationKind.EscapeName => file with { Text = EscapeName(file.Text ?? string.Empty, mutation) },
            MutationKind.ByteOrderMark => file with { Text = $"﻿{file.Text}" },
            MutationKind.Unreadable => file with { Text = null },
            _ => file with { Text = ChangeTree(file.Text ?? string.Empty, mutation, seeds) },
        };

        return seed with { Files = seed.Files.SetItem(index, changed) };
    }

    /// <summary>Removes one line of one C# file.</summary>
    /// <param name="seed">The project.</param>
    /// <param name="mutation">The change.</param>
    /// <returns>The changed project.</returns>
    private static LayoutSeed CutSource(LayoutSeed seed, Mutation mutation)
    {
        if (seed.Sources.IsEmpty)
        {
            return seed;
        }

        var index = mutation.File % seed.Sources.Length;
        List<string> lines = [.. seed.Sources[index].Split('\n')];
        lines.RemoveAt(mutation.Node % lines.Count);
        return seed with { Sources = seed.Sources.SetItem(index, string.Join('\n', lines)) };
    }

    /// <summary>Damages a layout's text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="mutation">The change.</param>
    /// <returns>The damaged text.</returns>
    private static string ChangeText(string text, Mutation mutation)
    {
        if (text.Length == 0)
        {
            return text;
        }

        var at = mutation.Node % text.Length;
        var length = Math.Min(1 + (mutation.Member % LongestRun), text.Length - at);
        return mutation.Kind switch
        {
            MutationKind.CutText => text.Remove(at, length),
            MutationKind.CopyText => text.Insert(at, text.Substring(mutation.Value % (text.Length - length + 1), length)),
            _ => text.Insert(at, Punctuation[mutation.Value % Punctuation.Length].ToString()),
        };
    }

    /// <summary>Writes one letter of a property name as an escape, which reads as the same name.</summary>
    /// <param name="text">The layout.</param>
    /// <param name="mutation">The change.</param>
    /// <returns>The layout with the letter escaped, or as it was when it has no name.</returns>
    private static string EscapeName(string text, Mutation mutation)
    {
        var names = new List<int>();
        for (var colon = text.IndexOf("\":", StringComparison.Ordinal); colon > 0; colon = text.IndexOf("\":", colon + 1, StringComparison.Ordinal))
        {
            var quote = text.LastIndexOf('"', colon - 1);
            if (quote >= 0 && quote + 1 < colon)
            {
                names.Add(quote + 1);
            }
        }

        if (names.Count == 0)
        {
            return text;
        }

        var at = names[mutation.Node % names.Count];
        return string.Create(CultureInfo.InvariantCulture, $"{text[..at]}\\u{(int)text[at]:x4}{text[(at + 1)..]}");
    }

    /// <summary>Changes one object or array of a layout, leaving text that is not JSON as it is.</summary>
    /// <param name="text">The layout.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    /// <returns>The changed layout.</returns>
    private static string ChangeTree(string text, Mutation mutation, LayoutSeeds seeds)
    {
        try
        {
            var root = JsonNode.Parse(text);
            var containers = new List<JsonNode>();
            Gather(root, containers);
            if (containers.Count == 0)
            {
                return text;
            }

            var target = containers[mutation.Node % containers.Count];
            if (target is JsonArray array)
            {
                ChangeArray(array, mutation, seeds);
            }
            else
            {
                ChangeObject(target.AsObject(), mutation, seeds);
            }

            return root!.ToJsonString(Unescaped);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException)
        {
            // Text damaged by an earlier change, with a property written twice, or with an escaped emoji cut in half is left as it is.
            return text;
        }
    }

    /// <summary>Lists the objects and arrays of a layout in document order.</summary>
    /// <param name="node">Where to start.</param>
    /// <param name="found">The objects and arrays found.</param>
    private static void Gather(JsonNode? node, List<JsonNode> found)
    {
        if (node is JsonArray array)
        {
            found.Add(array);
            foreach (var item in array)
            {
                Gather(item, found);
            }

            return;
        }

        if (node is not JsonObject members)
        {
            return;
        }

        found.Add(members);
        foreach (var member in members)
        {
            Gather(member.Value, found);
        }
    }

    /// <summary>Removes, repeats or adds an array's item.</summary>
    /// <param name="array">The array.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    private static void ChangeArray(JsonArray array, Mutation mutation, LayoutSeeds seeds)
    {
        if (array.Count > 0 && mutation.Kind is MutationKind.Remove or MutationKind.RenameKey)
        {
            array.RemoveAt(mutation.Member % array.Count);
            return;
        }

        if (array.Count > 0 && mutation.Kind == MutationKind.Add)
        {
            array.Add(array[mutation.Member % array.Count]?.DeepClone());
            return;
        }

        array.Insert(array.Count == 0 ? 0 : mutation.Member % array.Count, JsonNode.Parse(AnyValue(mutation, seeds)));
    }

    /// <summary>Removes, renames, replaces or adds an object's property.</summary>
    /// <param name="members">The object.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    private static void ChangeObject(JsonObject members, Mutation mutation, LayoutSeeds seeds)
    {
        if (mutation.Kind == MutationKind.Add || members.Count == 0)
        {
            var added = seeds.Keys[mutation.Value % seeds.Keys.Length];
            members[added] = JsonNode.Parse(ValueFor(added, mutation, seeds));
            return;
        }

        var name = members.GetAt(mutation.Member % members.Count).Key;
        switch (mutation.Kind)
        {
            case MutationKind.Remove:
            {
                _ = members.Remove(name);
                break;
            }

            case MutationKind.RenameKey:
            {
                var value = members[name];
                _ = members.Remove(name);
                members[seeds.Keys[mutation.Value % seeds.Keys.Length]] = value;
                break;
            }

            default:
            {
                members[name] = JsonNode.Parse(ValueFor(name, mutation, seeds));
                break;
            }
        }
    }

    /// <summary>Picks a value for a property: mostly one the seeds give it, sometimes any.</summary>
    /// <param name="name">The property.</param>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    /// <returns>The value as JSON.</returns>
    private static string ValueFor(string name, Mutation mutation, LayoutSeeds seeds) =>
        (mutation.File % OneInHowManyIsAny != 0 || name == ClassKey) && seeds.ValuesByKey.TryGetValue(name, out var values) ? values[mutation.Value % values.Length] : AnyValue(mutation, seeds);

    /// <summary>Picks any value, from the seeds or from the junk.</summary>
    /// <param name="mutation">The change.</param>
    /// <param name="seeds">The seeds.</param>
    /// <returns>The value as JSON.</returns>
    private static string AnyValue(Mutation mutation, LayoutSeeds seeds) =>
        mutation.Member % OneInHowManyIsJunk == 0 ? Junk[mutation.Value % Junk.Length] : seeds.Values[mutation.Value % seeds.Values.Length];
}
