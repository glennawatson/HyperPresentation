// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the generator skips what did not change, and writes again what a changed source changes.</summary>
public sealed class IconGeneratorCachingTests
{
    /// <summary>The steps of the pipeline, by the names the generator gives them.</summary>
    private static readonly string[] Steps = ["IconLayouts", "IconManifests", "IconScreens", "IconConflicts", "IconBaking"];

    /// <summary>Verifies that a second run after an unrelated change to the project's code takes every step from the cache.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedCodeChange_IsCachedInEveryStep()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        var first = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), compilation);

        var second = IconGeneratorRun.Again(first, IconGeneratorRun.Add(compilation, "namespace Sample; public sealed class Unrelated { }"));

        foreach (var step in Steps)
        {
            await Assert.That(Reasons(second, step).All(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue().Because(step);
        }

        await Assert.That(second.ScreenSource).IsEqualTo(first.ScreenSource);
    }

    /// <summary>Verifies that a second run after an unrelated file joins the project takes the icon steps from the cache.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedFile_IsCachedInTheIconSteps()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        var first = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), compilation);

        var second = IconGeneratorRun.Again(first, [], [new(folder.Combine("notes.txt"), "not a layout")], compilation);

        foreach (var step in new[] { "IconLayouts", "IconManifests", "IconScreens", "IconConflicts" })
        {
            await Assert.That(Reasons(second, step).All(static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue().Because(step);
        }
    }

    /// <summary>Verifies that a source that changed is baked again, changes the manifest, and changes what the generator writes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangedSource_ChangesTheOutput()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        var before = folder.Files();
        var first = IconGeneratorRun.Run(BakeTarget.Vulkan, before, compilation);

        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red, 1));
        _ = folder.Bake(IconSamples.Linux);
        var after = folder.Files();
        var second = IconGeneratorRun.Again(first, Manifests(before), Manifests(after), compilation);

        await Assert.That(second.Ids).IsEmpty();
        await Assert.That(second.ScreenSource).IsNotEqualTo(first.ScreenSource);
        await Assert.That(Reasons(second, "IconScreens").Any(static reason => reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New)).IsTrue();
    }

    /// <summary>Verifies that baking an unchanged source again gives the same manifest bytes and the same output, and leaves the manifest file alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnchangedSource_BakesToTheSameBytes()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var manifest = folder.ManifestFiles()[0];
        var bytes = await File.ReadAllBytesAsync(manifest);
        var written = File.GetLastWriteTimeUtc(manifest);
        var first = folder.Generate(BakeTarget.Vulkan);

        _ = folder.Bake(IconSamples.Linux);
        var second = folder.Generate(BakeTarget.Vulkan);

        await Assert.That(await File.ReadAllBytesAsync(manifest)).IsEquivalentTo(bytes);
        await Assert.That(File.GetLastWriteTimeUtc(manifest)).IsEqualTo(written);
        await Assert.That(second.ScreenSource).IsEqualTo(first.ScreenSource);
    }

    /// <summary>Verifies that the same source gives the same baked bytes on every run and every end point's format differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SameSource_BakesToTheSameBytesForAnEndPointAndDifferentOnesForOthers()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var linux = folder.ManifestFiles().Select(File.ReadAllText).Single();
        _ = folder.Bake(IconSamples.Linux);
        var again = folder.ManifestFiles().Select(File.ReadAllText).Single();
        _ = folder.Bake("Windows");
        var windows = folder.ManifestFiles().Select(File.ReadAllText).Single();

        await Assert.That(again).IsEqualTo(linux);
        await Assert.That(windows).IsNotEqualTo(linux);
    }

    /// <summary>Gets the manifests among a project's files.</summary>
    /// <param name="files">The files.</param>
    /// <returns>The manifests.</returns>
    private static LayoutText[] Manifests(LayoutText[] files) => [.. files.Where(static file => file.Path.EndsWith(".hpicons", StringComparison.Ordinal))];

    /// <summary>Gets why each output of a step was made in the last run.</summary>
    /// <param name="run">The run.</param>
    /// <param name="step">The step's name.</param>
    /// <returns>The reasons.</returns>
    private static IncrementalStepRunReason[] Reasons(IconRun run, string step) =>
        [.. run.Result.TrackedSteps[step].SelectMany(static tracked => tracked.Outputs).Select(static output => output.Reason)];
}
