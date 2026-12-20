// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks which projects get the generator and the analyzers from the packages, and how a project keeps them to itself.</summary>
/// <param name="feed">The packed packages.</param>
[ClassDataSource<PackedFeed>(Shared = SharedType.PerTestSession)]
public sealed class GeneratorPackageTests(PackedFeed feed)
{
    /// <summary>The package that holds the generator and the analyzers.</summary>
    private const string Controls = "HyperPresentation.Controls";

    /// <summary>The compiler's error for a partial property that no generator completed.</summary>
    private const string NotGenerated = "CS9248";

    /// <summary>The analyzers' error for an element type that does not exist.</summary>
    private const string UnknownElement = "HUI003";

    /// <summary>A class whose observable only the generator can write.</summary>
    private const string Follows = "public sealed partial class Counter { public partial IObservable<int> Counted { get; } }";

    /// <summary>A layout with a mistake only the analyzers report.</summary>
    private const string Mistaken = """{ "class": "Sample.View", "root": { "type": "Nothing" } }""";

    /// <summary>The app that uses the library, in a folder the library leaves out of its own files.</summary>
    private const string App = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="../Consumer.csproj" />
          </ItemGroup>
        </Project>
        """;

    /// <summary>The path of the app's project file, from the library's folder.</summary>
    private const string AppProject = "App/App.csproj";

    /// <summary>The library's setting that leaves the app's folder out of its own files.</summary>
    private const string WithoutApp = "\n    <DefaultItemExcludes>$(DefaultItemExcludes);App/**</DefaultItemExcludes>";

    /// <summary>What a project adds to stop the generator and the analyzers while it still uses the controls.</summary>
    private const string Removed = """

          </ItemGroup>
          <Target Name="RemoveHyperPresentationAnalyzers" BeforeTargets="CoreCompile">
            <ItemGroup>
              <Analyzer Remove="@(Analyzer)" Condition="$([System.String]::Copy('%(Filename)').StartsWith('HyperPresentation.Controls.'))" />
            </ItemGroup>
          </Target>
          <ItemGroup>
        """;

    /// <summary>Verifies one reference to any of the packages an app starts from brings the generator and the analyzers.</summary>
    /// <param name="package">The package.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Controls)]
    [Arguments("HyperPresentation.App")]
    [Arguments("HyperPresentation.Platform.Linux")]
    public async Task OnePackage_BringsTheGeneratorAndTheAnalyzers(string package)
    {
        using var project = new ConsumerProject(feed, string.Empty, string.Empty, package);
        project.Write("Counter.cs", Follows);

        var written = await project.BuildAsync();
        project.Write("View.ui.json", Mistaken);
        var checkedLayout = await project.BuildAsync();

        await Assert.That(written.Succeeded).IsTrue().Because(written.Output);
        await Assert.That(checkedLayout.Output).Contains(UnknownElement);
    }

    /// <summary>Verifies an app gets the generator from a library that uses the controls, unless the library keeps the package to itself.</summary>
    /// <param name="privately">Whether the library's reference is private.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Library_PassesTheGeneratorOnUnlessItsReferenceIsPrivate(bool privately)
    {
        var items = privately ? $"\n    <PackageReference Update=\"{Controls}\" PrivateAssets=\"all\" />" : string.Empty;
        using var library = new ConsumerProject(feed, WithoutApp, items, Controls);
        _ = Directory.CreateDirectory(Path.Combine(library.Folder, "App"));
        library.Write(AppProject, App);
        library.Write("App/Counter.cs", Follows);

        var run = await library.BuildAsync([AppProject]);

        await Assert.That(run.Succeeded).IsEqualTo(!privately).Because(run.Output);
        await Assert.That(run.Output.Contains(NotGenerated, StringComparison.Ordinal)).IsEqualTo(privately);
    }

    /// <summary>Verifies the target the guide gives stops the generator in a project that still uses the controls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovedAnalyzers_LeaveTheControls()
    {
        using var project = new ConsumerProject(feed, string.Empty, Removed, Controls);
        project.Write("Shown.cs", "public static class Shown { public static HyperPresentation.Controls.Elements.Label Text { get; } = new(); }");
        project.Write("View.ui.json", Mistaken);

        var builds = await project.BuildAsync();
        project.Write("Counter.cs", Follows);
        var notGenerated = await project.BuildAsync();

        await Assert.That(builds.Succeeded).IsTrue().Because(builds.Output);
        await Assert.That(notGenerated.Output).Contains(NotGenerated);
    }
}
