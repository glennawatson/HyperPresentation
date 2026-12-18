// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Icons.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>
/// The fuzzing of one end point's generator that the tests of each generator run: layouts and manifests of every shape a build can hand it,
/// from good ones to ones that are not what they say, are run through the generator as a build runs it.
/// </summary>
internal static class OwnGeneratorFuzz
{
    /// <summary>The path of the layout.</summary>
    private const string LayoutPath = "/project/Hub.ui.json";

    /// <summary>The path of the manifest.</summary>
    private const string ManifestPath = "/project/obj/Hub.ui.json.hpicons";

    /// <summary>The smaller side the sample icon is baked at.</summary>
    private const int SmallSide = 16;

    /// <summary>The larger side the sample icon is baked at.</summary>
    private const int LargeSide = 24;

    /// <summary>The most characters of noise a manifest of garbage has.</summary>
    private const int MostNoise = 40;

    /// <summary>The rules the generator reports.</summary>
    private static readonly string[] Rules =
    [
        IconPlanner.MissingId,
        IconPlanner.EmptyId,
        IconPlanner.UndecodableId,
        IconPlanner.RefusedId,
        IconPlanner.UnknownNameId,
        IconPlanner.NotBakedId,
        IconPlanner.ConflictId,
        IconPlanner.NotLoadableId,
    ];

    /// <summary>The members the sample icon's declaration may have besides its file.</summary>
    private static readonly string[] Members =
    [
        string.Empty,
        ", \"tint\": true",
        ", \"kind\": \"bitmap\"",
        ", \"x\": 1",
        ", \"platforms\": { \"Linux\": { \"file\": \"own.svg\" }, \"Windows\": 5 }",
    ];

    /// <summary>What the manifest of the layout is.</summary>
    private enum Shape
    {
        /// <summary>There is no manifest.</summary>
        Absent = 0,

        /// <summary>The bake of the icon.</summary>
        Good = 1,

        /// <summary>A bake that failed.</summary>
        Failed = 2,

        /// <summary>A bake whose bytes are not an icon.</summary>
        NotAnIcon = 3,

        /// <summary>Text that is not a manifest.</summary>
        Garbage = 4,
    }

    /// <summary>Runs the generator over any layout and any bake, and checks it only ever reports its own rules, at places inside the layout, and writes what compiles.</summary>
    internal static void AnyLayoutAndBake() =>
        Gen.Select(Gen.Int[0, Members.Length - 1], Gen.Enum<Shape>(), Gen.Enum<BakeStatus>(), Gen.String[0, MostNoise], Gen.Bool).Sample(
            static (member, bake, status, noise, matchesFile) =>
            {
                var text = IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, Members[member]);
                var files = new List<AdditionalText> { new LayoutText(LayoutPath, text) };
                var manifest = ManifestOf(bake, status, noise, matchesFile);
                if (manifest is not null)
                {
                    files.Add(new LayoutText(ManifestPath, manifest));
                }

                var run = OwnGeneratorRun.Run(files, OwnGeneratorRun.Compile(IconSamples.ScreenSource));

                string[] strange = [.. run.Ids.Where(static id => Array.IndexOf(Rules, id) < 0)];
                Diagnostic[] outside = [.. run.Problems.Where(problem => problem.Location.SourceSpan.End > text.Length)];
                if (strange.Length != 0 || outside.Length != 0 || (run.Ids.Length == 0 && run.CompileErrors.Length != 0))
                {
                    throw new InvalidOperationException($"The generator reported {string.Join(' ', run.Ids)} and wrote what does not compile: {string.Join(' ', run.CompileErrors)}.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Makes the text of a manifest.</summary>
    /// <param name="bake">What the manifest is.</param>
    /// <param name="status">The status of the entry of a bake that failed.</param>
    /// <param name="noise">Text for a manifest that is not one.</param>
    /// <param name="matchesFile">Whether the entry is for the file the layout declares.</param>
    /// <returns>The text, or <see langword="null"/> for no manifest.</returns>
    private static string? ManifestOf(Shape bake, BakeStatus status, string noise, bool matchesFile)
    {
        if (bake == Shape.Garbage)
        {
            return noise;
        }

        var file = matchesFile ? IconSamples.MarkFile : "other.svg";
        var entry = bake switch
        {
            Shape.Good => new ManifestEntry(IconSamples.Mark, file, BakeStatus.Baked, Convert.ToBase64String(Baked())),
            Shape.Failed => new ManifestEntry(IconSamples.Mark, file, status, "it failed"),
            Shape.NotAnIcon => new ManifestEntry(IconSamples.Mark, file, BakeStatus.Baked, "AAECAw=="),
            _ => null,
        };
        return entry is null ? null : new BakeManifest(LayoutPath, OwnEndPoint.Name, new([entry])).Write();
    }

    /// <summary>Makes the baked bytes of the sample icon in the end point's format.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] Baked() => BakedIconBytes.Mask(OwnEndPoint.Target, [SmallSide, LargeSide], static (_, x, y) => x >= 1 && y >= 1 ? byte.MaxValue : (byte)0);
}
