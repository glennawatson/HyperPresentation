// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a project that consumes the package gets its app's files from <c>app.ui.json</c> with no setting of its own.</summary>
/// <param name="feed">The packed packages.</param>
[ClassDataSource<PackedFeed>(Shared = SharedType.PerTestSession)]
public sealed class AppDescriptionPackageTests(PackedFeed feed)
{
    /// <summary>The app's description.</summary>
    private const string Description = """
        {
          "name": "Described", "id": "org.example.described", "version": "3.2.1", "publisher": "Example Ltd", "icon": "mark.svg",
          "links": [{ "scheme": "described", "name": "Described link" }]
        }
        """;

    /// <summary>Verifies a Linux build records the id and version and lays out the desktop's files beside the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ABuild_MakesTheFilesFromTheDescription()
    {
        using var project = new ConsumerProject(feed, "\n    <OutputType>Exe</OutputType>", string.Empty);
        project.Write("Program.cs", "System.Console.WriteLine();");
        project.Write("mark.svg", IconSamples.Svg(IconSamples.Red));
        project.Write("app.ui.json", Description);

        var run = await project.BuildAsync();

        await Assert.That(run.Succeeded).IsTrue().Because(run.Output);
        var share = Path.Combine(project.Output, "share");
        var entry = await File.ReadAllTextAsync(Path.Combine(share, "applications", "org.example.described.desktop"));
        await Assert.That(entry).Contains("\nName=Described\n");
        await Assert.That(entry).Contains("\nExec=Consumer %U\n");
        await Assert.That(File.Exists(Path.Combine(share, "metainfo", "org.example.described.metainfo.xml"))).IsTrue();
        await Assert.That(project.OutputFiles()).Contains("org.example.described.png");
        var version = FileVersionInfo.GetVersionInfo(Path.Combine(project.Output, $"{ConsumerProject.Name}.dll"));
        await Assert.That(version.ProductVersion).IsEqualTo("3.2.1");
        await Assert.That(version.ProductName).IsEqualTo("Described");
        await Assert.That(version.CompanyName).IsEqualTo("Example Ltd");
    }

    /// <summary>Verifies a description with no version leaves the build's own version on the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ABuild_WithNoDescribedVersion_KeepsTheBuilds()
    {
        using var project = new ConsumerProject(feed, "\n    <OutputType>Exe</OutputType>", string.Empty);
        project.Write("Program.cs", "System.Console.WriteLine();");
        project.Write("app.ui.json", """{ "name": "Unversioned", "id": "org.example.unversioned" }""");

        var run = await project.BuildAsync(["-p:Version=7.8.9-rc.1"]);

        await Assert.That(run.Succeeded).IsTrue().Because(run.Output);
        var version = FileVersionInfo.GetVersionInfo(Path.Combine(project.Output, $"{ConsumerProject.Name}.dll"));
        await Assert.That(version.ProductVersion).IsEqualTo("7.8.9-rc.1");
        await Assert.That(version.FileVersion).IsEqualTo("7.8.9.0");
        await Assert.That(version.ProductName).IsEqualTo("Unversioned");
    }
}
