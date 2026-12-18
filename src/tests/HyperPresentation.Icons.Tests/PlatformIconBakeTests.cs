// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon unique to an end point is baked from the end point's own file: named by a layout's <c>platforms</c> member, or found in a folder named for the end point.</summary>
public sealed class PlatformIconBakeTests
{
    /// <summary>The name of the Windows end point.</summary>
    private const string Windows = "Windows";

    /// <summary>The space around the square of the picture an end point has of its own.</summary>
    private const int OwnMargin = 1;

    /// <summary>The name of the file the Windows end point has of its own.</summary>
    private const string WindowsFile = "mark-win.svg";

    /// <summary>Verifies that a layout's own file for an end point is the one that end point bakes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_ALayoutsFileForAnEndPoint_IsTheOneItBakes()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(WindowsFile, IconSamples.Svg(IconSamples.Red, OwnMargin));
        const string icons = """ "mark": { "file": "mark.svg", "sizes": [16, 24], "platforms": { "Windows": { "file": "mark-win.svg" } } } """;
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Layout(IconSamples.Screen, icons, IconSamples.Mark));

        var linux = Bytes(folder, IconSamples.Linux);
        var windows = Bytes(folder, Windows);

        await Assert.That(windows.Entries[0].File).IsEqualTo(WindowsFile);
        await Assert.That(linux.Entries[0].File).IsEqualTo(IconSamples.MarkFile);
        await Assert.That(windows.Entries[0].Text).IsNotEqualTo(linux.Entries[0].Text);
    }

    /// <summary>Verifies the folder convention: a file of the same name in a folder named for the end point is the one that end point bakes, whatever the case of the folder.</summary>
    /// <param name="folderName">The name of the folder beside the file.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Windows)]
    [Arguments("windows")]
    public async Task Bake_AFileInAFolderForAnEndPoint_IsTheOneItBakes(string folderName)
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var shared = Bytes(folder, Windows);
        _ = Directory.CreateDirectory(folder.Combine(folderName));
        _ = folder.Write(Path.Combine(folderName, IconSamples.MarkFile), IconSamples.Svg(IconSamples.Red, OwnMargin));

        var own = Bytes(folder, Windows);
        var linux = Bytes(folder, IconSamples.Linux);

        await Assert.That(own.Entries[0].File).IsEqualTo(IconSamples.MarkFile);
        await Assert.That(own.Entries[0].Text).IsNotEqualTo(shared.Entries[0].Text);
        await Assert.That(linux.Entries[0].Text).IsEqualTo(Bytes(folder, IconSamples.Linux).Entries[0].Text);
    }

    /// <summary>Verifies that the folder of one end point does not change another's bake.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_AFolderForOneEndPoint_DoesNotChangeAnother()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var before = Bytes(folder, IconSamples.Linux);
        _ = Directory.CreateDirectory(folder.Combine(Windows));
        _ = folder.Write(Path.Combine(Windows, IconSamples.MarkFile), IconSamples.Svg(IconSamples.Red, OwnMargin));

        var after = Bytes(folder, IconSamples.Linux);

        await Assert.That(after.Entries[0].Text).IsEqualTo(before.Entries[0].Text);
    }

    /// <summary>Bakes the folder's layouts for an end point and reads the manifest.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="endPoint">The end point's name.</param>
    /// <returns>The manifest.</returns>
    private static BakeManifest Bytes(IconFolder folder, string endPoint)
    {
        var output = Path.Combine(folder.Manifests, endPoint);
        var written = IconBakeRun.Run(Directory.GetFiles(folder.Root, "*.ui.json"), endPoint, output, CancellationToken.None);
        return BakeManifest.Read(File.ReadAllText(written[0]))!;
    }
}
