// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that each end point's generator turns a layout and its baked icons into a registration and data the end point's loader accepts.</summary>
public sealed class BakedIconGeneratorTests
{
    /// <summary>The name of the Windows end point.</summary>
    private const string Windows = "Windows";

    /// <summary>The name of the macOS end point.</summary>
    private const string Apple = "MacOS";

    /// <summary>Verifies that each end point's generator writes a screen that compiles and loads icons in its own format.</summary>
    /// <param name="target">The end point's format.</param>
    /// <param name="endPoint">The end point's name.</param>
    /// <param name="alignment">The row alignment of the end point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan, "Linux", 4)]
    [Arguments(BakeTarget.Direct3D12, "Windows", 256)]
    [Arguments(BakeTarget.Metal, "MacOS", 16)]
    public async Task Generator_WritesAScreenTheLoaderAccepts(BakeTarget target, string endPoint, int alignment)
    {
        using var folder = new IconFolder();
        folder.WriteHub(endPoint);

        var run = IconGeneratorRun.Run(target, folder.Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));
        var screen = run.Screen(folder.Manifests);
        using var set = new IconSet(target);
        using var lease = set.Open(screen);
        _ = set.TryGet(IconSamples.Mark, out var image);

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert.That(screen.Target).IsEqualTo(target);
        await Assert.That(screen.Names).IsEquivalentTo([IconSamples.Mark]);
        await Assert.That(image).IsNotNull();
        await Assert.That(image!.IsMask).IsTrue();
        await Assert.That(image.Levels.Length).IsEqualTo(1 + 1);
        await Assert.That(image.Levels[0].RowBytes % alignment).IsEqualTo(0);
        await Assert.That(image.Levels[0].Offset % alignment).IsEqualTo(0);
    }

    /// <summary>Verifies that the output is the registration only, with the screen, the end point and the icon's identity in it and none of the icon's bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_WritesTheRegistrationAndNoBytes()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);

        var run = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));
        using var set = new IconSet(BakeTarget.Vulkan);
        using var lease = set.Open(run.Screen(folder.Manifests));
        _ = set.TryGet(IconSamples.Mark, out var image);
        var id = image!.Id.ToString("x16");

        await Assert.That(run.ScreenSource).Contains("namespace Sample");
        await Assert.That(run.ScreenSource).Contains("partial class HubView");
        await Assert.That(run.ScreenSource).Contains("\"Sample.HubView\", global::HyperPresentation.Controls.Icons.BakeTarget.Vulkan");
        await Assert.That(run.ScreenSource).Contains($"\"{id}\"");
        await Assert.That(run.ScreenSource).Contains("BakedResources.Source(typeof(HubView).Assembly");
        await Assert.That(run.AllSource).DoesNotContain("0x");
        await Assert.That(run.Result.GeneratedSources.Length).IsEqualTo(1);
    }

    /// <summary>Verifies that the size of the baked icons does not reach the generated source: a large picture gives a registration of the same size as a small one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_SourceSize_DoesNotDependOnTheIconsSize()
    {
        using var small = new IconFolder();
        small.WriteHub(IconSamples.Linux);
        using var large = new IconFolder();
        _ = large.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        var layout = IconSamples.Hub(IconSamples.Screen, IconSamples.Mark, IconSamples.MarkFile, string.Empty);
        _ = large.Write(IconFolder.HubLayout, layout.Replace(IconSamples.Sizes, "[16, 24, 32, 48, 64, 96, 128, 192, 256]", StringComparison.Ordinal));
        _ = large.Bake(IconSamples.Linux);

        var little = small.Generate(BakeTarget.Vulkan);
        var big = large.Generate(BakeTarget.Vulkan);

        await Assert.That(BytesBaked(large)).IsGreaterThan(BytesBaked(small));
        await Assert.That(big.ScreenSource.Length).IsEqualTo(little.ScreenSource.Length);
    }

    /// <summary>Verifies that a layout whose class has no namespace gets a screen with no namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_ScreenWithoutANamespace_IsWrittenWithout()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub("Plain", IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Bake(IconSamples.Linux);
        const string source = "public sealed partial class Plain { public static global::HyperPresentation.Controls.Icons.BakedScreen Screen() => BakedIcons(); }";

        var run = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), IconGeneratorRun.Compile(source));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert.That(run.ScreenSource).DoesNotContain("namespace");
        await Assert.That(run.ScreenSource).Contains("partial class Plain");
    }

    /// <summary>Verifies that a generator takes only the bake made for its own end point: icons baked for another are not baked for it, and fail the build.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Direct3D12)]
    [Arguments(BakeTarget.Metal)]
    public async Task Generator_IconsBakedForAnotherEndPoint_AreNotBakedForThisOne(BakeTarget target)
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);

        var run = IconGeneratorRun.Run(target, folder.Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEquivalentTo(["HPI006"]);
        await Assert.That(run.AllSource).IsEmpty();
    }

    /// <summary>
    /// Verifies that a project baked for several formats is registered once, by the generator of shared libraries, with every format,
    /// and that no end point's generator writes it as well.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedGenerator_ProjectBakedForSeveralEndPoints_RegistersEveryFormat()
    {
        using var folder = new IconFolder();
        var files = Several(folder, IconSamples.MarkFile, IconSamples.Linux, Windows, Apple);
        var compilation = IconGeneratorRun.Compile(IconSamples.ScreenSource);

        var shared = IconGeneratorRun.RunShared(files, compilation);
        var linux = IconGeneratorRun.Run(BakeTarget.Vulkan, files, compilation);

        await Assert.That(shared.Ids).IsEmpty();
        await Assert.That(shared.CompileErrors).IsEmpty();
        await Assert.That(shared.ScreenSource).Contains("BakeTarget.Vulkan, new string[]");
        await Assert.That(shared.ScreenSource).Contains("OtherFormats = new global::HyperPresentation.Controls.Icons.BakedScreen[]");
        await Assert.That(shared.ScreenSource).Contains("BakeTarget.Direct3D12, new string[]");
        await Assert.That(shared.ScreenSource).Contains("BakeTarget.Metal, new string[]");
        await Assert.That(linux.Ids).IsEmpty();
        await Assert.That(linux.AllSource).IsEmpty();
    }

    /// <summary>Verifies that a project baked for one format is left to the end point's generator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedGenerator_ProjectBakedForOneFormat_WritesNothing()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);

        var run = IconGeneratorRun.RunShared(folder.Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.AllSource).IsEmpty();
    }

    /// <summary>Verifies that what is wrong with an icon in every format is reported once, and stops the registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedGenerator_ProblemInEveryFormat_IsReportedOnce()
    {
        using var folder = new IconFolder();
        var files = Several(folder, "gone.svg", IconSamples.Linux, Windows);

        var run = IconGeneratorRun.RunShared(files, IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEquivalentTo(["HPI001"]);
        await Assert.That(run.AllSource).IsEmpty();
    }

    /// <summary>Verifies that only the exact setting <c>false</c> opts out of baking, in any case and with spaces, and that opting out writes and reports nothing.</summary>
    /// <param name="setting">The value of the opt out setting.</param>
    /// <param name="bakes">Whether the generator writes the screen.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("false", false)]
    [Arguments("FALSE", false)]
    [Arguments(" False ", false)]
    [Arguments("true", true)]
    [Arguments("1", true)]
    [Arguments("", true)]
    [Arguments("off", true)]
    [Arguments("0", true)]
    [Arguments("no", true)]
    public async Task Generator_OnlyTheExactOptOut_TurnsBakingOff(string setting, bool bakes)
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);

        var run = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), IconSamples.OptOut(setting), IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.ScreenSource.Length > 0).IsEqualTo(bakes);
    }

    /// <summary>Verifies that opting out reports no icon error, because nothing is baked: a layout with an unbaked icon or an unknown name builds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_OptedOut_ReportsNoIconErrors()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, string.Empty);
        var layout = IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty);
        _ = folder.Write(IconFolder.HubLayout, layout.Replace("\"iconName\": \"mark\"", "\"iconName\": \"ghost\"", StringComparison.Ordinal));

        var optedOut = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), IconSamples.OptOut("false"), IconGeneratorRun.Compile(IconSamples.ScreenSource));
        var baking = IconGeneratorRun.Run(BakeTarget.Vulkan, folder.Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(optedOut.Ids).IsEmpty();
        await Assert.That(baking.Ids).IsNotEmpty();
    }

    /// <summary>Adds up the sizes of the baked icons' files a bake wrote.</summary>
    /// <param name="folder">The folder the bake wrote in.</param>
    /// <returns>The bytes.</returns>
    private static long BytesBaked(IconFolder folder) => Directory.GetFiles(folder.Manifests, "*.hpic").Sum(static path => new FileInfo(path).Length);

    /// <summary>Bakes the hub layout for several end points.</summary>
    /// <param name="folder">The folder it is baked in.</param>
    /// <param name="file">The file the layout gives its icon.</param>
    /// <param name="endPoints">The end points.</param>
    /// <returns>The layout and the manifests.</returns>
    private static List<LayoutText> Several(IconFolder folder, string file, params string[] endPoints)
    {
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, file, string.Empty));
        var layouts = Directory.GetFiles(folder.Root, "*.ui.json");
        var files = new List<LayoutText>(folder.Files().Where(static text => !text.Path.EndsWith(".hpicons", StringComparison.Ordinal)));
        foreach (var endPoint in endPoints)
        {
            var manifests = IconBakeRun.Run(layouts, endPoint, Path.Combine(folder.Manifests, endPoint), CancellationToken.None);
            files.AddRange(manifests.Select(static path => new LayoutText(path, File.ReadAllText(path))));
        }

        return files;
    }
}
