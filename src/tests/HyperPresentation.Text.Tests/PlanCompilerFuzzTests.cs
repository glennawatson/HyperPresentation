// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes layout tables with one default script, then compiles generated feature requests and checks the lookups against a plain merge.</summary>
public sealed class PlanCompilerFuzzTests
{
    /// <summary>The most features in a table.</summary>
    private const int MostFeatures = 4;

    /// <summary>The most lookups in a table.</summary>
    private const int MostLookups = 5;

    /// <summary>The most stages in a plan.</summary>
    private const int MostStages = 3;

    /// <summary>The most requests in a stage.</summary>
    private const int MostRequests = 3;

    /// <summary>The largest value of a request.</summary>
    private const int LargestValue = 4;

    /// <summary>The feature tags.</summary>
    private static readonly uint[] FeatureTags = [OtTag.Of("liga"), OtTag.Of("kern"), OtTag.Of("calt"), OtTag.Of("ccmp")];

    /// <summary>The generator of a feature: a tag and some lookups.</summary>
    private static readonly Gen<Feature> Features = Gen.Select(
        Gen.Int[0, FeatureTags.Length - 1],
        Gen.Int[0, MostLookups - 1].Array[0, MostLookups],
        static (tag, lookups) => new Feature(FeatureTags[tag], lookups));

    /// <summary>The generator of a request for a feature.</summary>
    private static readonly Gen<FeatureRequest> Requests = Gen.Select(
        Gen.Int[0, FeatureTags.Length - 1],
        Gen.OneOf(ShapeMasks.Global, ShapeMasks.Isolated, ShapeMasks.Final, ShapeMasks.Initial),
        Gen.Int[0, LargestValue],
        static (tag, mask, value) => new FeatureRequest(FeatureTags[tag], mask, value));

    /// <summary>Verifies every stage holds the lookups its requests name once each, with masks joined and the largest value, and the first stage also holds the required feature's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequests_CompileToThePlainMerge()
    {
        var cases = new CaseCount();
        var stages = Requests.Array[0, MostRequests].Array[0, MostStages];
        Gen.Select(Features.Array[1, MostFeatures], stages, Gen.Int[-1, MostFeatures - 1], Gen.Bool).Sample(
            (features, requests, required, unknownScript) =>
            {
                _ = cases.Add();
                int[] listed = [.. Enumerable.Range(0, features.Length)];
                var requiredFeature = required < features.Length ? required : -1;
                var table = new OtLayoutTable(Write(features, listed, requiredFeature));
                ReadOnlySpan<uint> scripts = unknownScript ? [OtTag.Of("zzzz")] : [OtTags.DefaultScript];
                var compiled = PlanCompiler.Compile(table, scripts, 0, requests);
                return compiled.Length == requests.Length && Enumerable.Range(0, requests.Length).All(stage =>
                    Describe(compiled[stage]) == Describe(Expected(features, listed, requiredFeature, requests[stage], stage == 0)));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table with no lookups, or no table at all, gives an empty stage for every stage asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequests_AreEmptyStagesWithoutATable()
    {
        var cases = new CaseCount();
        var stages = Requests.Array[0, MostRequests].Array[0, MostStages];
        Gen.Select(stages, Gen.Bool).Sample(
            (requests, absent) =>
            {
                _ = cases.Add();
                var table = new OtLayoutTable(absent ? ReadOnlyMemory<byte>.Empty : TableAssembler.Assemble("i:65536 0 0 0 0"));
                var compiled = PlanCompiler.Compile(table, [OtTags.DefaultScript], 0, requests);
                return compiled.Length == requests.Length && Array.TrueForAll(compiled, static stage => stage.Length == 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Works out the lookups of a stage the plain way.</summary>
    /// <param name="features">The features of the table.</param>
    /// <param name="listed">The features the language system lists.</param>
    /// <param name="required">The required feature, or -1.</param>
    /// <param name="requests">The requests of the stage.</param>
    /// <param name="first">Whether this is the first stage, which also has the required feature.</param>
    /// <returns>The entries, by lookup.</returns>
    private static LookupEntry[] Expected(Feature[] features, int[] listed, int required, FeatureRequest[] requests, bool first)
    {
        var merged = new SortedDictionary<int, LookupEntry>();
        if (first && required >= 0)
        {
            foreach (var lookup in features[required].Lookups)
            {
                Join(merged, new(lookup, ShapeMasks.Global, 1));
            }
        }

        foreach (var request in requests)
        {
            foreach (var index in listed.Where(index => features[index].Tag == request.Tag))
            {
                foreach (var lookup in features[index].Lookups)
                {
                    Join(merged, new(lookup, request.Mask, request.Value));
                }
            }
        }

        return [.. merged.Values];
    }

    /// <summary>Adds an entry to the merge: the masks are joined and the larger value is kept.</summary>
    /// <param name="merged">The merge.</param>
    /// <param name="entry">The entry.</param>
    private static void Join(SortedDictionary<int, LookupEntry> merged, LookupEntry entry) =>
        merged[entry.Lookup] = merged.TryGetValue(entry.Lookup, out var seen) ? seen with { Mask = seen.Mask | entry.Mask, Value = Math.Max(seen.Value, entry.Value) } : entry;

    /// <summary>Writes entries as text so two lists compare.</summary>
    /// <param name="entries">The entries.</param>
    /// <returns>The text.</returns>
    private static string Describe(LookupEntry[] entries) => string.Join(';', entries.Select(static entry => $"{entry.Lookup}/{entry.Mask:X}/{entry.Value}"));

    /// <summary>Writes a layout table with one default script whose default language system lists some features.</summary>
    /// <param name="features">The features.</param>
    /// <param name="listed">The features the language system lists.</param>
    /// <param name="required">The required feature, or -1.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Write(Feature[] features, int[] listed, int required)
    {
        var records = string.Join(' ', features.Select(static feature => $"hex:{feature.Tag:X8} {{ 0 {feature.Lookups.Length} {string.Join(' ', feature.Lookups)} }}"));
        var lookups = string.Join(' ', Enumerable.Repeat("{ 1 0 0 }", MostLookups));
        var system = $"{{ 0 {(required < 0 ? ushort.MaxValue : required)} {listed.Length} {string.Join(' ', listed)} }}";
        return [.. TableAssembler.Assemble($"i:65536 {{ 1 hex:{OtTags.DefaultScript:X8} {{ {system} 0 }} }} {{ {features.Length} {records} }} {{ {MostLookups} {lookups} }}")];
    }

    /// <summary>The model of a feature.</summary>
    /// <param name="Tag">The tag.</param>
    /// <param name="Lookups">The lookups it applies.</param>
    private sealed record Feature(uint Tag, int[] Lookups);
}
