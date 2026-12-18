// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Icons.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the pipeline an end point's generator registers has its named steps, which the caching of a build is told apart by, whatever the files are.</summary>
public sealed class IconPipelineFuzzTests
{
    /// <summary>The path of the layout.</summary>
    private const string LayoutPath = "/project/Hub.ui.json";

    /// <summary>The path of the layout's manifest, without which the step that reads manifests has nothing to run on.</summary>
    private const string ManifestPath = "/project/obj/Hub.ui.json.hpicons";

    /// <summary>The most files a run is given.</summary>
    private const int MostFiles = 3;

    /// <summary>The most characters of a file's text.</summary>
    private const int MostText = 30;

    /// <summary>The names of the steps.</summary>
    private static readonly string[] Steps = [IconPipeline.LayoutsStep, IconPipeline.ManifestsStep, IconPipeline.ScreensStep, IconPipeline.ConflictsStep, IconPipeline.SwitchStep];

    /// <summary>Fuzzes the names: they are not empty and no two steps share one.</summary>
    [Test]
    [Category("Fuzz")]
    public void Steps_AnyTwoSteps_HaveDistinctNames() =>
        Gen.Select(Gen.Int[0, Steps.Length - 1], Gen.Int[0, Steps.Length - 1]).Sample(
            static (first, second) =>
            {
                if (Steps[first].Length == 0 || (first == second) != (Steps[first] == Steps[second]))
                {
                    throw new InvalidOperationException("Two steps share a name, or a step has none.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>
    /// Fuzzes the registration: whatever other files the project has beside a layout and its manifest, every step of the pipeline runs and is tracked by
    /// its name. The step that reads manifests runs only on a manifest, so one is always there.
    /// </summary>
    [Test]
    [Category("Fuzz")]
    public void Register_AnyFilesBesideALayout_TracksEveryNamedStep() =>
        Gen.Select(Gen.OneOf("layout.ui.json", "notes.txt", "x.hpicons", "Hub.ui.json.hpicons").Array[0, MostFiles], Gen.String[0, MostText]).Sample(
            static (names, text) =>
            {
                var files = new List<AdditionalText>(names.Select(name => new LayoutText($"/project/{name}", text)))
                {
                    new LayoutText(LayoutPath, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty)),
                    new LayoutText(ManifestPath, new BakeManifest(LayoutPath, OwnEndPoint.Name, new([])).Write()),
                };

                var run = OwnGeneratorRun.Run(files, OwnGeneratorRun.Compile(IconSamples.ScreenSource));

                var tracked = run.Driver.GetRunResult().Results[0].TrackedSteps;
                string[] missing = [.. Steps.Where(step => !tracked.ContainsKey(step))];
                if (missing.Length != 0)
                {
                    throw new InvalidOperationException($"The steps {string.Join(", ", missing)} of the pipeline were not tracked.");
                }
            },
            iter: FuzzCounts.CostlyIterations);
}
