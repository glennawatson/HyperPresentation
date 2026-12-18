// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks what the generator's pipeline reads: which files are layouts and manifests, which are not, and how it matches them.</summary>
public sealed class IconPipelineTests
{
    /// <summary>Verifies that a layout or a manifest the compiler cannot read is passed over, and fails nothing but the icon that needed it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pipeline_UnreadableFiles_AreLeftOut()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var manifest = folder.ManifestFiles()[0];
        var layout = folder.Combine(IconFolder.HubLayout);
        var layoutText = new LayoutText(layout, await File.ReadAllTextAsync(layout));
        var manifestText = new LayoutText(manifest, await File.ReadAllTextAsync(manifest));
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);

        var noLayout = IconGeneratorRun.Run(BakeTarget.Vulkan, [new UnreadableFile(layout), manifestText], compilation);
        var noManifest = IconGeneratorRun.Run(BakeTarget.Vulkan, [layoutText, new UnreadableFile(manifest)], compilation);

        await Assert.That(noLayout.Ids).IsEmpty();
        await Assert.That(noLayout.ScreenSource).IsEmpty();
        await Assert.That(noManifest.Ids).IsEquivalentTo(["HPI006"]);
    }

    /// <summary>Verifies that the manifest of another layout is not taken for this layout's, and layout paths are matched without regard to case.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pipeline_ManifestsAreMatchedByLayoutPath()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var manifest = folder.ManifestFiles()[0];
        var layout = folder.Combine(IconFolder.HubLayout);
        var layoutText = await File.ReadAllTextAsync(layout);
        var manifestText = await File.ReadAllTextAsync(manifest);
        var other = BakeManifest.Read(manifestText)! with { Layout = "/elsewhere/Other.ui.json" };
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);

        var apart = IconGeneratorRun.Run(BakeTarget.Vulkan, [new LayoutText(layout, layoutText), new LayoutText(manifest, other.Write())], compilation);
        var matched = IconGeneratorRun.Run(BakeTarget.Vulkan, [new LayoutText(layout.ToUpperInvariant(), layoutText), new LayoutText(manifest, manifestText)], compilation);

        await Assert.That(apart.Ids).IsEquivalentTo(["HPI006"]);
        await Assert.That(matched.Ids).IsEmpty();
        await Assert.That(matched.ScreenSource).IsNotEmpty();
    }

    /// <summary>Verifies the app's description is not read as a layout, and a file whose name only ends like it is.</summary>
    /// <param name="path">The file.</param>
    /// <param name="isLayout">Whether it is read as a layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("app.ui.json", false)]
    [Arguments("/project/app.ui.json", false)]
    [Arguments("C:\\project\\APP.UI.JSON", false)]
    [Arguments("/project/myapp.ui.json", true)]
    public async Task Pipeline_TheAppDescription_IsNotALayout(string path, bool isLayout)
    {
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        var file = new LayoutText(path, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));

        var run = IconGeneratorRun.Run(BakeTarget.Vulkan, [file], compilation);

        await Assert.That(run.Ids.Length > 0).IsEqualTo(isLayout);
    }

    /// <summary>Verifies that files that are neither layouts nor manifests are not read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pipeline_OtherFiles_AreNotRead()
    {
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);
        var notes = new LayoutText("/project/notes.txt", IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));

        var run = IconGeneratorRun.Run(BakeTarget.Vulkan, [notes], compilation);

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.Result.GeneratedSources).IsEmpty();
    }

    /// <summary>Verifies that every end point's generator is built from the same pipeline: each registers for its own format.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan)]
    [Arguments(BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal)]
    public async Task Generator_IsForItsOwnEndPoint(BakeTarget target)
    {
        using var folder = new IconFolder();
        var endPoint = EndPoints.NameOf(target);
        folder.WriteHub(endPoint);

        var run = folder.Generate(target);

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.ScreenSource).Contains($"BakeTarget.{target}");
    }

    /// <summary>Verifies that no generator is made for a format that is no end point.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generators_HaveNoEndPointForNone() =>
        await Assert.That(static () => EndPointGenerators.For(BakeTarget.None)).Throws<ArgumentOutOfRangeException>();
}
