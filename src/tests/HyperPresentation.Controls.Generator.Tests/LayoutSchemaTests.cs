// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json.Nodes;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks that the checked-in layout schema and element reference are the ones the element types make. Set
/// <c>HYPERPRESENTATION_WRITE_SCHEMA</c> to 1 to write them again after changing an element.
/// </summary>
public sealed class LayoutSchemaTests
{
    /// <summary>The schema's place under the repository's root.</summary>
    private const string Schema = "src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json";

    /// <summary>The place of the format's own parts under the repository's root.</summary>
    private const string Format = "src/tests/HyperPresentation.Controls.Generator.Tests/LayoutFormat.schema.json";

    /// <summary>Verifies that the checked-in schema is up to date.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Schema_MatchesElements()
    {
        var built = LayoutSchema.Build(await File.ReadAllTextAsync(Find(Format)));

        await Matches(Find(Schema), built);
    }

    /// <summary>Verifies that the checked-in element reference is up to date.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task Reference_MatchesElements() => Matches(Find("docs/layout-elements.md"), LayoutElementReference.Build());

    /// <summary>Verifies that every element and member is described, and every definition referred to exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Schema_IsDescribedAndComplete()
    {
        var schema = JsonNode.Parse(LayoutSchema.Build(await File.ReadAllTextAsync(Find(Format))))!;
        var undescribed = new List<string>();
        var missing = new List<string>();
        foreach (var element in LayoutElements.All())
        {
            var definition = schema["$defs"]![element.Type.Name]!;
            if (string.IsNullOrEmpty(definition["description"]?.GetValue<string>()))
            {
                undescribed.Add(element.Type.Name);
            }

            foreach (var member in definition["properties"]!.AsObject())
            {
                if (string.IsNullOrEmpty(member.Value!["description"]?.GetValue<string>()))
                {
                    undescribed.Add($"{element.Type.Name}.{member.Key}");
                }
            }
        }

        FindMissing(schema, schema["$defs"]!.AsObject(), missing);

        await Assert.That(undescribed).IsEmpty();
        await Assert.That(missing).IsEmpty();
    }

    /// <summary>Collects the references under a node that name no definition.</summary>
    /// <param name="node">The node.</param>
    /// <param name="defs">The definitions.</param>
    /// <param name="missing">The references found.</param>
    private static void FindMissing(JsonNode? node, JsonObject defs, List<string> missing)
    {
        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                FindMissing(item, defs, missing);
            }

            return;
        }

        if (node is not JsonObject members)
        {
            return;
        }

        foreach (var member in members)
        {
            if (member.Key == "$ref" && member.Value!.GetValue<string>() is var target && !defs.ContainsKey(target[(target.LastIndexOf('/') + 1)..]))
            {
                missing.Add(target);
            }

            FindMissing(member.Value, defs, missing);
        }
    }

    /// <summary>Checks a checked-in file against what is built, writing it first when asked to.</summary>
    /// <param name="path">The file.</param>
    /// <param name="built">What it should hold.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    private static async Task Matches(string path, string built)
    {
        if (Environment.GetEnvironmentVariable("HYPERPRESENTATION_WRITE_SCHEMA") == "1")
        {
            await File.WriteAllTextAsync(path, built);
        }

        var kept = (await File.ReadAllTextAsync(path)).ReplaceLineEndings("\n");

        await Assert.That(kept).IsEqualTo(built);
    }

    /// <summary>Finds a checked-in file by walking up from the test binaries to the repository's root.</summary>
    /// <param name="relative">The file's place under the root.</param>
    /// <returns>Its path.</returns>
    /// <exception cref="FileNotFoundException">The file is not above the test binaries.</exception>
    private static string Find(string relative)
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
        {
            var candidate = Path.Combine(at.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"{relative} is not above the test binaries.");
    }
}
