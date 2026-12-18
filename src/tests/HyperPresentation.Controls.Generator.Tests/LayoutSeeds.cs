// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text.Json;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// The layouts the layout fuzzer starts from: projects of layout files and C# sources that together use every element, key and
/// member shape the generator reads, and many it refuses. They are read from <c>Seeds/layout-seeds.json</c>.
/// </summary>
/// <param name="Seeds">The projects.</param>
/// <param name="Keys">Every property name the layouts use.</param>
/// <param name="Values">Every value the layouts give a property, as JSON.</param>
/// <param name="ValuesByKey">The values each property name is given, as JSON.</param>
internal sealed record LayoutSeeds(
    ImmutableArray<LayoutSeed> Seeds,
    ImmutableArray<string> Keys,
    ImmutableArray<string> Values,
    Dictionary<string, ImmutableArray<string>> ValuesByKey)
{
    /// <summary>Reads the seed file beside the tests.</summary>
    /// <returns>The seeds and what their layouts hold.</returns>
    internal static LayoutSeeds Load()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seeds", "layout-seeds.json")));
        string[] texts = [.. document.RootElement.GetProperty("sources").EnumerateArray().Select(static source => source.GetString()!)];
        var projects = ImmutableArray.CreateBuilder<LayoutSeed>();
        var byKey = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var entry in document.RootElement.GetProperty("seeds").EnumerateArray())
        {
            var files = entry.GetProperty("files").EnumerateArray().Select(static file => new SeedFile(file[0].GetString()!, file[1].GetString()!)).ToImmutableArray();
            var own = entry.GetProperty("sources").EnumerateArray().Select(id => texts[id.GetInt32()]).ToImmutableArray();
            var translate = entry.TryGetProperty("translate", out var written) ? written.GetString() : null;
            projects.Add(new(files, own, translate));
            foreach (var file in files)
            {
                Collect(file.Text ?? string.Empty, byKey);
            }
        }

        var values = byKey.Values.SelectMany(static set => set).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToImmutableArray();
        var map = byKey.ToDictionary(static pair => pair.Key, static pair => pair.Value.ToImmutableArray(), StringComparer.Ordinal);
        return new(projects.ToImmutable(), [.. byKey.Keys], values, map);
    }

    /// <summary>Gathers the property names and values of a layout, when it is well formed.</summary>
    /// <param name="text">The layout.</param>
    /// <param name="byKey">The values found so far, by property name.</param>
    private static void Collect(string text, SortedDictionary<string, SortedSet<string>> byKey)
    {
        try
        {
            using var layout = JsonDocument.Parse(text);
            Collect(layout.RootElement, byKey);
        }
        catch (JsonException)
        {
            // A seed that is not JSON has no names or values to share.
        }
    }

    /// <summary>Gathers the property names and values under an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="byKey">The values found so far, by property name.</param>
    private static void Collect(JsonElement element, SortedDictionary<string, SortedSet<string>> byKey)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                Collect(item, byKey);
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (!byKey.TryGetValue(property.Name, out var values))
            {
                values = new(StringComparer.Ordinal);
                byKey.Add(property.Name, values);
            }

            _ = values.Add(property.Value.GetRawText());
            Collect(property.Value, byKey);
        }
    }
}
