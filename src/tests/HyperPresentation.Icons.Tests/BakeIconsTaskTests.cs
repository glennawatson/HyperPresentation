// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using TaskItem = Microsoft.Build.Utilities.TaskItem;
using TaskUnderTest = BuildTask::HyperPresentation.Icons.BakeIconsTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the MSBuild task that bakes a project's icons.</summary>
public sealed class BakeIconsTaskTests
{
    /// <summary>Verifies that the task bakes every layout that declares icons and hands the manifests back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_BakesTheLayoutsAndReturnsTheManifests()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        var layout = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        var plain = folder.Write("Plain.ui.json", """{ "class": "Sample.Plain", "root": { "type": "Column" } }""");
        var task = new TaskUnderTest { BuildEngine = new FakeBuildEngine(), Layouts = [new TaskItem(layout), new TaskItem(plain)], EndPoint = IconSamples.Linux, OutputDirectory = folder.Manifests };

        var succeeded = task.Execute();

        await Assert.That(succeeded).IsTrue();
        await Assert.That(task.Manifests.Length).IsEqualTo(1);
        await Assert.That(File.Exists(task.Manifests[0].ItemSpec)).IsTrue();
        await Assert.That(task.Manifests[0].ItemSpec).IsEqualTo(IconBakeRun.ManifestPath(layout, Path.Combine(folder.Manifests, IconSamples.Linux)));
        await Assert.That(task.Blobs.Length).IsEqualTo(1);
        await Assert.That(task.Blobs[0].ItemSpec).EndsWith(".hpic");
    }

    /// <summary>Verifies that Linux's two render back ends, Vulkan and the managed CPU one, are one bake: baking for either writes the same files in the same place.</summary>
    /// <param name="backend">The name of the back end.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Vulkan")]
    [Arguments("Cpu")]
    public async Task Execute_ForEachOfLinuxsBackEnds_IsTheSameBake(string backend)
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        var layout = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        var linux = new TaskUnderTest { BuildEngine = new FakeBuildEngine(), Layouts = [new TaskItem(layout)], EndPoint = IconSamples.Linux, OutputDirectory = folder.Manifests };
        var named = new TaskUnderTest { BuildEngine = new FakeBuildEngine(), Layouts = [new TaskItem(layout)], EndPoint = backend, OutputDirectory = folder.Manifests };

        _ = linux.Execute();
        _ = named.Execute();

        await Assert.That(named.Manifests.Select(static item => item.ItemSpec)).IsEquivalentTo(linux.Manifests.Select(static item => item.ItemSpec));
        await Assert.That(named.Blobs.Select(static item => item.ItemSpec)).IsEquivalentTo(linux.Blobs.Select(static item => item.ItemSpec));
    }

    /// <summary>Verifies that an end point that is not one fails the build with an error that names the property.</summary>
    /// <param name="endPoint">The end point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("Plan9")]
    public async Task Execute_ForAnUnknownEndPoint_FailsTheBuild(string endPoint)
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = new TaskUnderTest { BuildEngine = engine, EndPoint = endPoint, OutputDirectory = folder.Manifests };

        var succeeded = task.Execute();

        await Assert.That(succeeded).IsFalse();
        await Assert.That(engine.Errors.Count).IsEqualTo(1);
        await Assert.That(engine.Errors[0]).Contains("HyperPresentationEndPoint");
    }
}
