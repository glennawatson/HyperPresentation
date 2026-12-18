// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes whole script, feature and lookup lists byte by byte from a model and checks every lookup in the table against that model.</summary>
public sealed class OtLayoutTableFuzzTests
{
    /// <summary>The most features in a table.</summary>
    private const int MostFeatures = 5;

    /// <summary>The most lookups in a table.</summary>
    private const int MostLookups = 6;

    /// <summary>The most scripts in a table.</summary>
    private const int MostScripts = 3;

    /// <summary>The size of the header of the table.</summary>
    private const int Header = 10;

    /// <summary>The size of a record of a tag and an offset.</summary>
    private const int TagRecord = 6;

    /// <summary>The size of the default offset and the count that start a script table.</summary>
    private const int ScriptHead = 4;

    /// <summary>The size of the parameters offset and the count that start a feature table.</summary>
    private const int FeatureHead = 4;

    /// <summary>The size of a lookup table with no subtables.</summary>
    private const int LookupSize = 6;

    /// <summary>The number that says a language system has no required feature.</summary>
    private const int NoRequired = 0xFFFF;

    /// <summary>The script tags.</summary>
    private static readonly uint[] ScriptTags = [OtTag.Of("DFLT"), OtTag.Of("latn"), OtTag.Of("arab"), OtTag.Of("deva")];

    /// <summary>The feature tags.</summary>
    private static readonly uint[] FeatureTags = [OtTag.Of("liga"), OtTag.Of("kern"), OtTag.Of("calt"), OtTag.Of("ccmp")];

    /// <summary>The language tags.</summary>
    private static readonly uint[] LanguageTags = [OtTag.Of("ARA "), OtTag.Of("TRK "), OtTag.Of("HIN ")];

    /// <summary>The generator of whole tables.</summary>
    private static readonly Gen<Layout> Layouts = Gen.Int[1, MostFeatures].SelectMany(static features => Gen.Int[0, MostLookups].SelectMany(lookups => LayoutFor(features, lookups)));

    /// <summary>Verifies the lookup count, the offset of every lookup, and the refusal of every number outside them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTable_HasTheLookupsWritten()
    {
        var cases = new CaseCount();
        Gen.Select(Layouts, FuzzNumbers.Number).Sample(
            (layout, number) =>
            {
                _ = cases.Add();
                var table = new OtLayoutTable(Write(layout));
                var ok = table.LookupCount == layout.Lookups && table.IsPresent == (layout.Lookups > 0) && ((uint)number < (uint)layout.Lookups || table.LookupOffset(number) == -1);
                for (var i = 0; i < layout.Lookups; i++)
                {
                    ok &= table.LookupOffset(i) > 0;
                }

                return ok;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every script written is found, with its language systems, features and lookups, and a script not written is not found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyScript_IsFoundWithItsFeaturesAndLookups()
    {
        var cases = new CaseCount();
        Gen.Select(Layouts, Gen.Int[0, FeatureTags.Length - 1], Gen.Int[0, LanguageTags.Length - 1]).Sample(
            (layout, featurePick, languagePick) =>
            {
                _ = cases.Add();
                var table = new OtLayoutTable(Write(layout));
                var ok = true;
                foreach (var script in layout.Scripts)
                {
                    ok &= table.TryFindScript(script.Tag, out var offset);
                    var wanted = Array.Find(script.Languages, language => language.Tag == LanguageTags[languagePick]);
                    ok &= LangSysMatches(layout, table, offset, 0, script.Default);
                    ok &= LangSysMatches(layout, table, offset, LanguageTags[languagePick], wanted?.System ?? script.Default);
                    ok &= table.FindLangSys(offset, LanguageTags[languagePick]) >= 0 && FeatureTags[featurePick] != 0;
                }

                return ok && !table.TryFindScript(OtTag.Of("zzzz"), out _);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a missing list to fill is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindFeaturesAndFeatureLookups_MissingList_AreRefused()
    {
        var table = new OtLayoutTable(ReadOnlyMemory<byte>.Empty);

        using (Assert.Multiple())
        {
            await Assert.That(() => table.FindFeatures(0, 0, null!)).Throws<ArgumentNullException>();
            await Assert.That(() => table.FeatureLookups(0, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies data too short for a header is a table with no lookups, and a table damaged at any bytes is read or refused with the format exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShortOrDamagedData_IsAbsentOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, Header - 1], DamagedBytes.Of(Layouts.Select(Write)), Gen.Int[-1, MostLookups]).Sample(
            (short_, damaged, index) =>
            {
                _ = cases.Add();
                var none = new OtLayoutTable(short_);
                try
                {
                    var table = new OtLayoutTable(damaged);
                    _ = table.IsPresent;
                    _ = table.LookupOffset(index);
                    _ = table.TryFindScript(ScriptTags[0], out var offset);
                    var list = new List<int>();
                    table.FindFeatures(table.FindLangSys(offset, 0), FeatureTags[0], list);
                    return !none.IsPresent && none.LookupCount == 0;
                }
                catch (FontFormatException)
                {
                    return !none.IsPresent;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes the generator of tables with a number of features and a number of lookups.</summary>
    /// <param name="features">The number of features.</param>
    /// <param name="lookups">The number of lookups.</param>
    /// <returns>The generator.</returns>
    private static Gen<Layout> LayoutFor(int features, int lookups)
    {
        var numbers = lookups == 0 ? Gen.Const(Array.Empty<int>()) : Gen.Int[0, lookups - 1].Array[0, MostLookups];
        var feature = Gen.Select(Gen.Int[0, FeatureTags.Length - 1], numbers, static (tag, indices) => new Feature(FeatureTags[tag], indices));
        return Gen.Select(feature.Array[features], ScriptsFor(features), (list, scripts) => new Layout(list, scripts, lookups));
    }

    /// <summary>Makes the generator of the scripts of a table, whose language systems name features among the first of those it has.</summary>
    /// <param name="features">The number of features.</param>
    /// <returns>The generator.</returns>
    private static Gen<Script[]> ScriptsFor(int features)
    {
        var sys = Gen.Select(Gen.Int[-1, features - 1], Gen.Int[0, features - 1].HashSet[0, features], static (required, indices) => new LangSys(required, [.. indices.Order()]));
        var language = Gen.Select(Gen.Int[0, LanguageTags.Length - 1], sys, static (tag, system) => new Language(LanguageTags[tag], system));
        var script = Gen.Select(sys, language.Array[0, 1], static (def, languages) => new Script(0, def, languages));
        return script.Array[1, MostScripts].Select(static scripts => Enumerable.Select(scripts, static (item, i) => item with { Tag = ScriptTags[i] }).ToArray());
    }

    /// <summary>Checks a language system against the model: its required feature and the features it lists.</summary>
    /// <param name="layout">The model.</param>
    /// <param name="table">The table.</param>
    /// <param name="script">The offset of the script.</param>
    /// <param name="language">The language tag, or zero.</param>
    /// <param name="expected">The model of the system the language should find.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool LangSysMatches(Layout layout, OtLayoutTable table, int script, uint language, LangSys expected)
    {
        var system = table.FindLangSys(script, language);
        var required = table.RequiredFeature(system);
        var requiredMatches = expected.Required < 0 ? required == -1 : required >= 0 && LookupsOf(table, required).SequenceEqual(layout.Features[expected.Required].Lookups);
        var ok = requiredMatches;
        foreach (var tag in FeatureTags)
        {
            var found = new List<int>();
            table.FindFeatures(system, tag, found);
            int[][] wanted = [.. expected.Indices.Where(index => layout.Features[index].Tag == tag).Select(index => layout.Features[index].Lookups)];
            ok &= found.Count == wanted.Length;
            for (var i = 0; ok && i < wanted.Length; i++)
            {
                ok = LookupsOf(table, found[i]).SequenceEqual(wanted[i]);
            }
        }

        return ok;
    }

    /// <summary>Reads the lookups of a feature.</summary>
    /// <param name="table">The table.</param>
    /// <param name="feature">The offset of the feature.</param>
    /// <returns>The lookup numbers.</returns>
    private static int[] LookupsOf(OtLayoutTable table, int feature)
    {
        var found = new List<int>();
        table.FeatureLookups(feature, found);
        return [.. found];
    }

    /// <summary>Writes a table from its model.</summary>
    /// <param name="layout">The model.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Write(Layout layout)
    {
        var scriptList = WriteScripts(layout.Scripts);
        var featureList = WriteFeatures(layout.Features);
        var lookupList = WriteLookups(layout.Lookups);
        var featuresAt = Header + scriptList.Length;
        return [.. OtTables.Words([1, 0, Header, featuresAt, featuresAt + featureList.Length]), .. scriptList, .. featureList, .. lookupList];
    }

    /// <summary>Writes a script list: a count, a record for each script, then each script with its language systems.</summary>
    /// <param name="scripts">The scripts.</param>
    /// <returns>The bytes.</returns>
    private static byte[] WriteScripts(Script[] scripts)
    {
        byte[][] tables = [.. scripts.Select(WriteScript)];
        var list = new List<byte>(OtTables.Words([scripts.Length]));
        var offset = sizeof(ushort) + (scripts.Length * TagRecord);
        for (var i = 0; i < scripts.Length; i++)
        {
            list.AddRange(Tag(scripts[i].Tag));
            list.AddRange(OtTables.Words([offset]));
            offset += tables[i].Length;
        }

        foreach (var table in tables)
        {
            list.AddRange(table);
        }

        return [.. list];
    }

    /// <summary>Writes one script: the offset of its default language system, a count, a record for each other language, then the language systems.</summary>
    /// <param name="script">The script.</param>
    /// <returns>The bytes.</returns>
    private static byte[] WriteScript(Script script)
    {
        var systems = new List<byte[]> { WriteLangSys(script.Default) };
        systems.AddRange(script.Languages.Select(static language => WriteLangSys(language.System)));
        var head = ScriptHead + (script.Languages.Length * TagRecord);
        var bytes = new List<byte>(OtTables.Words([head, script.Languages.Length]));
        var offset = head + systems[0].Length;
        for (var i = 0; i < script.Languages.Length; i++)
        {
            bytes.AddRange(Tag(script.Languages[i].Tag));
            bytes.AddRange(OtTables.Words([offset]));
            offset += systems[i + 1].Length;
        }

        foreach (var system in systems)
        {
            bytes.AddRange(system);
        }

        return [.. bytes];
    }

    /// <summary>Writes a language system: a lookup order, the required feature, a count and the features.</summary>
    /// <param name="system">The language system.</param>
    /// <returns>The bytes.</returns>
    private static byte[] WriteLangSys(LangSys system) =>
        OtTables.Words([0, system.Required < 0 ? NoRequired : system.Required, system.Indices.Length, .. system.Indices]);

    /// <summary>Writes a feature list: a count, a record for each feature, then each feature with its lookups.</summary>
    /// <param name="features">The features.</param>
    /// <returns>The bytes.</returns>
    private static byte[] WriteFeatures(Feature[] features)
    {
        var list = new List<byte>(OtTables.Words([features.Length]));
        var offset = sizeof(ushort) + (features.Length * TagRecord);
        foreach (var feature in features)
        {
            list.AddRange(Tag(feature.Tag));
            list.AddRange(OtTables.Words([offset]));
            offset += FeatureHead + (feature.Lookups.Length * sizeof(ushort));
        }

        foreach (var feature in features)
        {
            list.AddRange(OtTables.Words([0, feature.Lookups.Length, .. feature.Lookups]));
        }

        return [.. list];
    }

    /// <summary>Writes a lookup list of lookups with no subtables.</summary>
    /// <param name="count">The number of lookups.</param>
    /// <returns>The bytes.</returns>
    private static byte[] WriteLookups(int count)
    {
        var list = new List<byte>(OtTables.Words([count]));
        for (var i = 0; i < count; i++)
        {
            list.AddRange(OtTables.Words([sizeof(ushort) + (count * sizeof(ushort)) + (i * LookupSize)]));
        }

        for (var i = 0; i < count; i++)
        {
            list.AddRange(OtTables.Words([1, 0, 0]));
        }

        return [.. list];
    }

    /// <summary>Writes a tag as four bytes.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Tag(uint tag)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, tag);
        return bytes;
    }

    /// <summary>The model of a table.</summary>
    /// <param name="Features">The features.</param>
    /// <param name="Scripts">The scripts.</param>
    /// <param name="Lookups">The number of lookups.</param>
    private sealed record Layout(Feature[] Features, Script[] Scripts, int Lookups);

    /// <summary>The model of a feature.</summary>
    /// <param name="Tag">The tag.</param>
    /// <param name="Lookups">The lookups it applies.</param>
    private sealed record Feature(uint Tag, int[] Lookups);

    /// <summary>The model of a script.</summary>
    /// <param name="Tag">The tag.</param>
    /// <param name="Default">The default language system.</param>
    /// <param name="Languages">The other language systems.</param>
    private sealed record Script(uint Tag, LangSys Default, Language[] Languages);

    /// <summary>The model of a language system of a script.</summary>
    /// <param name="Tag">The language tag.</param>
    /// <param name="System">The language system.</param>
    private sealed record Language(uint Tag, LangSys System);

    /// <summary>The model of a language system.</summary>
    /// <param name="Required">The feature it requires, or -1.</param>
    /// <param name="Indices">The features it lists, in order.</param>
    private sealed record LangSys(int Required, int[] Indices);
}
