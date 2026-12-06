// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the layout schema lists every element, property and signal as the element types have them.</summary>
public sealed class LayoutSchemaTests
{
    /// <summary>The schema's place under the repository's root.</summary>
    private static readonly string[] SchemaPath = ["src", "HyperPresentation.Controls", "Declarative", "hyperpresentation-layout.schema.json"];

    /// <summary>
    /// Verifies that the checked-in schema is the one the element types make. Set HYPERPRESENTATION_WRITE_SCHEMA to 1 to write it again
    /// after changing an element.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Schema_MatchesElements()
    {
        var path = FindSchema();
        var built = LayoutSchema.Build();
        if (Environment.GetEnvironmentVariable("HYPERPRESENTATION_WRITE_SCHEMA") == "1")
        {
            await File.WriteAllTextAsync(path, built);
        }

        var kept = (await File.ReadAllTextAsync(path)).ReplaceLineEndings("\n");

        await Assert.That(kept).IsEqualTo(built);
    }

    /// <summary>
    /// Verifies that the checked-in element reference is the one the element types make. Set HYPERPRESENTATION_WRITE_SCHEMA to 1 to write it
    /// again after changing an element.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reference_MatchesElements()
    {
        var path = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(FindSchema()))))!, "docs", "layout-elements.md");
        var built = LayoutSchema.BuildReference();
        if (Environment.GetEnvironmentVariable("HYPERPRESENTATION_WRITE_SCHEMA") == "1")
        {
            await File.WriteAllTextAsync(path, built);
        }

        var kept = File.Exists(path) ? (await File.ReadAllTextAsync(path)).ReplaceLineEndings("\n") : string.Empty;

        await Assert.That(kept).IsEqualTo(built);
    }

    /// <summary>Verifies that every element the schema lists has a definition with a description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryElement_IsDescribed()
    {
        var undescribed = new List<string>();
        var schema = System.Text.Json.Nodes.JsonNode.Parse(LayoutSchema.Build())!;
        foreach (var type in LayoutSchema.ElementTypes())
        {
            if (string.IsNullOrEmpty(schema["$defs"]?[type.Name]?["description"]?.GetValue<string>()))
            {
                undescribed.Add(type.Name);
            }
        }

        await Assert.That(undescribed).IsEmpty();
    }

    /// <summary>Finds the checked-in schema by walking up from the test binaries to the repository's root.</summary>
    /// <returns>The schema's path.</returns>
    /// <exception cref="FileNotFoundException">The schema is not above the test binaries.</exception>
    private static string FindSchema()
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
        {
            var candidate = Path.Combine([at.FullName, .. SchemaPath]);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("The layout schema is not above the test binaries.");
    }
}
