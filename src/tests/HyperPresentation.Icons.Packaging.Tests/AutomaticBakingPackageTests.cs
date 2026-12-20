// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>
/// Checks that baking just happens: a project that only references the Linux end point's package, packed as the release packs it, bakes its
/// icons and embeds them with nothing set, and only an explicit setting opts out. Each test builds a real project against the packed packages.
/// </summary>
/// <param name="feed">The packed packages the projects restore from.</param>
[ClassDataSource<PackedFeed>(Shared = SharedType.PerTestSession)]
[Category("Packaging")]
public sealed class AutomaticBakingPackageTests(PackedFeed feed)
{
    /// <summary>The number of baked formats.</summary>
    private const int Formats = 3;

    /// <summary>The class of the screen the project's layout describes.</summary>
    private const string ScreenClass = "Consumer.HubView";

    /// <summary>The setting that opts out of baking, written as a project property.</summary>
    private const string OptOut = "\n    <HyperPresentationBakeIcons>false</HyperPresentationBakeIcons>";

    /// <summary>The C# a project that opted out writes to load its icons itself, when it asks for it.</summary>
    private const string RuntimeScreen = """
        namespace Consumer;

        public sealed partial class HubView
        {
            private static global::HyperPresentation.Controls.Icons.BakedScreen BakedIcons() =>
                global::HyperPresentation.Icons.RuntimeIcons.Load(
                    "Consumer.HubView",
                    global::HyperPresentation.Controls.Icons.BakeTarget.Vulkan,
                    [new("mark", global::System.IO.File.ReadAllBytes("mark.svg"))],
                    global::System.Threading.CancellationToken.None);
        }
        """;

    /// <summary>Verifies that a project that sets nothing is built with its icons baked and embedded, and that its project file really sets nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectThatSetsNothing_BuildsWithBakedResources()
    {
        using var project = WithIcon(string.Empty, string.Empty);

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.ProjectFile).DoesNotContain("HyperPresentationBake");
        await Assert.That(project.Manifests().Length).IsEqualTo(1);
        await Assert.That(project.BakedResources().Length).IsEqualTo(1);
        await Assert.That(project.References("HyperPresentation.Icons.Baking")).IsFalse();
    }

    /// <summary>Verifies that only the exact setting <c>false</c> opts out: <c>true</c>, <c>1</c> and any other value still bake.</summary>
    /// <param name="value">The value of the setting.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("true")]
    [Arguments("1")]
    [Arguments("off")]
    [Arguments("0")]
    public async Task OtherValuesOfTheSetting_StillBake(string value)
    {
        using var project = WithIcon($"\n    <HyperPresentationBakeIcons>{value}</HyperPresentationBakeIcons>", string.Empty);

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.BakedResources().Length).IsEqualTo(1);
    }

    /// <summary>Verifies that a project that opts out bakes nothing, embeds nothing, and loads its icons only because its own code asks for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectThatOptsOut_BakesNothingAndLoadsWhenAsked()
    {
        using var project = WithIcon(OptOut, $"\n    <PackageReference Include=\"HyperPresentation.Icons\" Version=\"{feed.Version}\" />");
        project.Write("Runtime.cs", RuntimeScreen);

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.Manifests()).IsEmpty();
        await Assert.That(project.BakedResources()).IsEmpty();
        await Assert.That(project.References("HyperPresentation.Icons")).IsTrue();
    }

    /// <summary>Verifies that what a project that sets nothing builds holds no build time code and none of the pictures the icons came from: only the baked data in its assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectThatSetsNothing_OutputHoldsNoBuildCodeAndNoPictures()
    {
        using var project = WithIcon(string.Empty, string.Empty);

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        var files = project.OutputFiles();
        await Assert.That(files).Contains($"{ConsumerProject.Name}.dll");
        await Assert.That(files.Where(static name => name.StartsWith("HyperPresentation.Icons", StringComparison.Ordinal))).IsEmpty();
        await Assert.That(files.Where(static name => name.StartsWith("Microsoft.Build", StringComparison.Ordinal))).IsEmpty();
        await Assert.That(files.Where(static name => Path.GetExtension(name) is ".svg" or ".png" or ".hpic")).IsEmpty();
    }

    /// <summary>Verifies that a project that opts out and does not load its icons does not build, rather than showing icons that are not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectThatOptsOutAndLoadsNothing_DoesNotBuild()
    {
        using var project = WithIcon(OptOut, string.Empty);

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsFalse();
        await Assert.That(build.Output).Contains("CS0103");
        await Assert.That(build.Output).Contains("BakedIcons");
    }

    /// <summary>Verifies that a source that cannot be decoded fails the build with the rule for it, when nothing is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UndecodableSource_FailsTheBuild()
    {
        using var project = WithIcon(string.Empty, string.Empty);
        project.Write("mark.svg", "this is not a picture");

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsFalse();
        await Assert.That(build.Output).Contains("HPI003");
    }

    /// <summary>Verifies that an icon name no layout declares fails the build with the rule for it, when nothing is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownIconName_FailsTheBuild()
    {
        using var project = WithIcon(string.Empty, string.Empty);
        var layout = IconSamples.Hub(ScreenClass, IconSamples.Mark, IconSamples.MarkFile, string.Empty);
        project.Write("Hub.ui.json", layout.Replace("\"iconName\": \"mark\"", "\"iconName\": \"ghost\"", StringComparison.Ordinal));

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsFalse();
        await Assert.That(build.Output).Contains("HPI005");
    }

    /// <summary>Verifies that a project can ask to bake for more than the end point it references: the extra end point's icons are baked and embedded too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtraEndPoint_IsBakedAndEmbeddedToo()
    {
        using var project = WithIcon(string.Empty, "\n    <HyperPresentationBakePlatform Include=\"Windows\" />");

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.BakedResources().Length).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that Linux's two back ends are one bake: naming Vulkan and the CPU back end as well as Linux embeds the icon once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxsTwoBackEnds_AreOneBake()
    {
        using var project = WithIcon(string.Empty, "\n    <HyperPresentationBakePlatform Include=\"Vulkan\" />\n    <HyperPresentationBakePlatform Include=\"Cpu\" />");

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.BakedResources().Length).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies that a library the end points share, which references the controls and the baking package and no end point's, builds
    /// with its icons baked in every format and embedded.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedLibrary_IsBakedForEveryEndPoint()
    {
        var baking = $"\n    <PackageReference Include=\"HyperPresentation.Icons.Baking\" Version=\"{feed.Version}\" />";
        using var project = WithIcon(string.Empty, baking, "HyperPresentation.Controls");

        var build = await project.BuildAsync();

        await Assert.That(build.Succeeded).IsTrue().Because(build.Output);
        await Assert.That(project.Manifests().Length).IsEqualTo(Formats);
        await Assert.That(project.BakedResources().Length).IsEqualTo(Formats);
    }

    /// <summary>Makes a project that references the package, with a layout that shows one icon and the icon's file.</summary>
    /// <param name="properties">What the project file adds as properties.</param>
    /// <param name="items">What the project file adds as items.</param>
    /// <returns>The project.</returns>
    private ConsumerProject WithIcon(string properties, string items) => WithIcon(properties, items, "HyperPresentation.Platform.Linux");

    /// <summary>Makes a project that references a chosen package, with a layout that shows one icon and the icon's file.</summary>
    /// <param name="properties">What the project file adds as properties.</param>
    /// <param name="items">What the project file adds as items.</param>
    /// <param name="package">The package referenced.</param>
    /// <returns>The project.</returns>
    private ConsumerProject WithIcon(string properties, string items, string package)
    {
        var project = new ConsumerProject(feed, properties, items, package);
        project.Write("mark.svg", IconSamples.Svg(IconSamples.Red));
        project.Write("Hub.ui.json", IconSamples.Hub(ScreenClass, IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        return project;
    }
}
