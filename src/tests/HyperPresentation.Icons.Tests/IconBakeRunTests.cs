// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the work of the build's bake: which layouts it bakes, what its manifests say of each icon, and what it leaves alone.</summary>
public sealed class IconBakeRunTests
{
    /// <summary>The layout of a screen with no icons.</summary>
    private const string PlainLayout = """{ "class": "Sample.Plain", "root": { "type": "Column" } }""";

    /// <summary>Verifies that a layout that no longer declares icons loses the manifest it had, and a file that is not a layout has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_LayoutsWithoutIcons_HaveNoManifest()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var manifest = folder.ManifestFiles()[0];
        _ = folder.Write(IconFolder.HubLayout, PlainLayout);
        var missing = folder.Combine("Missing.ui.json");

        var notJson = folder.Write("NotJson.ui.json", "this is not json");
        var directory = Directory.CreateDirectory(folder.Combine("Directory.ui.json")).FullName;

        var written = IconBakeRun.Run([folder.Combine(IconFolder.HubLayout), missing, notJson, directory], IconSamples.Linux, folder.Manifests, CancellationToken.None);

        await Assert.That(written).IsEmpty();
        await Assert.That(File.Exists(manifest)).IsFalse();
    }

    /// <summary>Verifies what the manifest says of an icon whose file cannot be read, in each way a file cannot be read.</summary>
    /// <param name="file">The file the layout declares.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("absent.svg")]
    [Arguments("folder")]
    [Arguments("bad\0name.svg")]
    public async Task Run_UnreadableFiles_AreMissing(string file)
    {
        using var project = new IconFolder();
        _ = Directory.CreateDirectory(project.Combine("folder"));
        _ = project.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, file.Replace("\0", "\\u0000", StringComparison.Ordinal), string.Empty));

        var written = IconBakeRun.Run([project.Combine(IconFolder.HubLayout)], IconSamples.Linux, project.Manifests, CancellationToken.None);
        var manifest = BakeManifest.Read(await File.ReadAllTextAsync(written[0]))!;

        await Assert.That(manifest.Entries[0].Status).IsEqualTo(BakeStatus.Missing);
        await Assert.That(manifest.Entries[0].Text).Contains("cannot be read");
    }

    /// <summary>Verifies that an end point that is not one is refused, with the names that are, and bad arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_RefusesWhatItCannotRunFor()
    {
        using var folder = new IconFolder();

        await Assert.That(() => IconBakeRun.Run([], "Plan9", folder.Manifests, CancellationToken.None)).Throws<ArgumentException>();
        await Assert.That(() => IconBakeRun.Run(null!, IconSamples.Linux, folder.Manifests, CancellationToken.None)).Throws<ArgumentNullException>();
        await Assert.That(static () => IconBakeRun.Run([], IconSamples.Linux, string.Empty, CancellationToken.None)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that a bake that is cancelled stops before the next layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_WhenCancelled_Throws()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(() => IconBakeRun.Run([folder.Combine(IconFolder.HubLayout)], IconSamples.Linux, folder.Manifests, cancelled.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that manifests of two layouts that share a file name are kept apart, and are named after the layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManifestPath_KeepsLayoutsOfOneNameApart()
    {
        var one = IconBakeRun.ManifestPath("/a/Hub.ui.json", "/out");
        var other = IconBakeRun.ManifestPath("/b/Hub.ui.json", "/out");

        await Assert.That(one).IsNotEqualTo(other);
        await Assert.That(Path.GetFileName(one)).StartsWith("Hub.ui.json.");
        await Assert.That(one).EndsWith(BakeManifest.Extension);
    }
}
