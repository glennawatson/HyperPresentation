// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Changes the numbers, glyph lists and joins of the layout tables the tests use, and runs substitution and positioning over any
/// glyphs with any definitions. A table may be bad, but running it may fail only as a bad font.
/// </summary>
public sealed class LayoutSeedFuzzTests
{
    /// <summary>The most lookups in one table.</summary>
    private const int MostLookups = 4;

    /// <summary>The most changes to one table.</summary>
    private const int MostChanges = 4;

    /// <summary>The most glyphs in one run.</summary>
    private const int MostGlyphs = 10;

    /// <summary>One past the largest glyph the tables name often.</summary>
    private const int Glyphs = 16;

    /// <summary>The largest number a change often writes.</summary>
    private const int Small = 12;

    /// <summary>The largest number a change writes.</summary>
    private const int Large = 65_535;

    /// <summary>Gets one change to a table's text.</summary>
    private static Gen<Change> Changes { get; } = Gen.Select(
        Gen.Int[0, Large],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Small]), (FuzzCounts.Common, Gen.Int[-Small, Glyphs]), (FuzzCounts.Rare, Gen.Int[-Large, Large])),
        static (at, value) => new Change(at, value));

    /// <summary>Gets a run of glyphs.</summary>
    private static Gen<int[]> Run { get; } = Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Glyphs]), (FuzzCounts.Rare, Gen.Int[0, Large])).Array[1, MostGlyphs];

    /// <summary>Verifies any changed table runs over any glyphs, or fails as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChangedTable_RunsOrFailsAsBadFont()
    {
        var seeds = Seeds.Load();
        var checkedCases = 0;
        var lookup = Gen.Int[0, seeds.Lookups.Length - 1];
        Gen.Select(
            lookup.Array[1, MostLookups],
            Changes.Array[0, MostChanges],
            Gen.Int[0, seeds.Definitions.Length - 1],
            Changes.Array[0, MostChanges],
            Gen.OneOf(Run.Select(static glyphs => string.Join(' ', glyphs.Select(static glyph => glyph.ToString(CultureInfo.InvariantCulture)))), Gen.OneOf([.. seeds.Glyphs])),
            Gen.Select(Gen.Bool, Gen.Int[0, MostLookups], Gen.UInt))
            .Sample(
                (lookups, changes, definition, definitionChanges, glyphs, options) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var parts = lookups.SelectMany(index => seeds.Lookups[index].Split(';', StringSplitOptions.TrimEntries)).ToArray();
                    var changed = Apply(parts[0], changes);
                    parts[0] = changed;
                    return Shape(parts, Apply(seeds.Definitions[definition], definitionChanges), glyphs, options);
                },
                iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Writes new numbers over some of a table's numbers, keeping its structure.</summary>
    /// <param name="text">The table's text.</param>
    /// <param name="changes">The changes.</param>
    /// <returns>The changed text.</returns>
    private static string Apply(string text, Change[] changes)
    {
        var characters = text.Split(' ');
        foreach (var (at, value) in changes)
        {
            var place = at % characters.Length;
            var token = characters[place];
            var written = value.ToString(CultureInfo.InvariantCulture);
            if (int.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
            {
                characters[place] = written;
            }
            else if (token.StartsWith("cov:", StringComparison.Ordinal))
            {
                characters[place] = $"cov:{Math.Abs(value) % Glyphs},{token[(token.IndexOf(':', StringComparison.Ordinal) + 1)..]}";
            }
        }

        return string.Join(' ', characters);
    }

    /// <summary>Substitutes and positions a run with a table.</summary>
    /// <param name="lookups">The table's lookups.</param>
    /// <param name="definitions">The glyph definitions.</param>
    /// <param name="glyphs">The run.</param>
    /// <param name="options">The direction, the lookup to run and its value.</param>
    /// <returns><see langword="true"/> when it ran, or failed only as a bad font.</returns>
    private static bool Shape(string[] lookups, string definitions, string glyphs, (bool RightToLeft, int Lookup, uint Value) options)
    {
        try
        {
            var table = LayoutHarness.Table(lookups);
            var gdef = LayoutHarness.Gdef(definitions);
            var substituted = LayoutHarness.Substitute(table, gdef, glyphs);
            _ = LayoutHarness.SubstituteOne(table, glyphs, options.Lookup % table.LookupCount, (int)(options.Value % MostLookups), options.Value);
            _ = LayoutHarness.Position(table, gdef, glyphs, options.RightToLeft);

            // A rule that feeds itself grows the run to thousands of glyphs, of which the first few are enough to position.
            var kept = string.Join(' ', substituted.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(MostGlyphs + MostGlyphs));
            _ = LayoutHarness.Position(table, gdef, kept.Length == 0 ? glyphs : kept, options.RightToLeft, options.Lookup % table.LookupCount);
            return LayoutHarness.ZeroMarkAdvances(gdef, glyphs).Length > 0;
        }
        catch (FontFormatException)
        {
            return true;
        }
    }

    /// <summary>One change to a table's text.</summary>
    /// <param name="At">Which token.</param>
    /// <param name="Value">What is written.</param>
    private sealed record Change(int At, int Value);

    /// <summary>The tables the tests use.</summary>
    /// <param name="Lookups">Lookups, some several joined with semicolons.</param>
    /// <param name="Definitions">Glyph definitions.</param>
    /// <param name="Glyphs">Runs of glyphs.</param>
    private sealed record Seeds(ImmutableArray<string> Lookups, ImmutableArray<string> Definitions, ImmutableArray<string> Glyphs)
    {
        /// <summary>Reads the seed file beside the tests.</summary>
        /// <returns>The seeds.</returns>
        internal static Seeds Load()
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Seeds", "layout-seeds.json")));
            return new(Strings(document, nameof(Lookups)), Strings(document, nameof(Definitions)), Strings(document, nameof(Glyphs)));
        }

        /// <summary>Reads a list of strings.</summary>
        /// <param name="document">The file.</param>
        /// <param name="name">The list's name.</param>
        /// <returns>The strings.</returns>
        private static ImmutableArray<string> Strings(JsonDocument document, string name) =>
            [.. document.RootElement.GetProperty(name).EnumerateArray().Select(static element => element.GetString() ?? string.Empty)];
    }
}
