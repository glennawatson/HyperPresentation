// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using CsCheck;
using HyperPresentation.Controls.Icons;
using TaskItem = Microsoft.Build.Utilities.TaskItem;
using TaskUnderTest = BuildTask::HyperPresentation.Icons.BakeIconsTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the build task fails with one error for an end point that is none, and for any other bakes the layouts it is given and hands back what it wrote.</summary>
public sealed class BakeIconsTaskFuzzTests
{
    /// <summary>The most layouts a task is given.</summary>
    private const int MostLayouts = 3;

    /// <summary>The most characters of an end point's name generated.</summary>
    private const int MostName = 10;

    /// <summary>Fuzzes the end point: any name is a failed build with exactly one error and nothing handed back, or a successful one that names the files it wrote.</summary>
    [Test]
    [Category("Fuzz")]
    public void Execute_AnyEndPoint_FailsWithOneErrorOrHandsBackWhatItWrote() =>
        Gen.Select(Gen.String[0, MostName], Gen.Bool.Array[0, MostLayouts]).Sample(
            static (endPoint, declares) =>
            {
                using var folder = new IconFolder();
                var layouts = new List<string>();
                for (var i = 0; i < declares.Length; i++)
                {
                    var text = declares[i] ? IconSamples.Hub($"Sample.View{i}", IconSamples.Mark, $"absent{i}.svg", string.Empty) : """{ "class": "Sample.Plain", "root": { } }""";
                    layouts.Add(folder.Write($"L{i}.ui.json", text));
                }

                var engine = new FakeBuildEngine();
                var task = new TaskUnderTest { BuildEngine = engine, Layouts = [.. layouts.Select(static path => new TaskItem(path))], EndPoint = endPoint, OutputDirectory = folder.Manifests };
                var isEndPoint = EndPoints.TargetOf(endPoint) != BakeTarget.None;

                var succeeded = task.Execute();

                var manifestCount = task.Manifests.Length;
                var expectedCount = isEndPoint ? declares.Count(static declared => declared) : 0;
                var missing = !Array.TrueForAll(task.Manifests, static item => File.Exists(item.ItemSpec));
                if (succeeded != isEndPoint || engine.Errors.Count != (isEndPoint ? 0 : 1) || manifestCount != expectedCount || missing || task.Blobs.Length != 0)
                {
                    throw new InvalidOperationException($"\"{endPoint}\" gave {succeeded} with {engine.Errors.Count} errors and {manifestCount} manifests.");
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
}
