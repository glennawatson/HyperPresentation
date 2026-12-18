// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that every way an icon can fail to be baked fails the build with an error of its own, at the place in the layout, and writes nothing.</summary>
public sealed class IconBuildErrorTests
{
    /// <summary>The name of the other layout in the two layout tests.</summary>
    private const string OtherLayout = "Other.ui.json";

    /// <summary>Verifies HPI001: a source file that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingSource_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Bake(IconSamples.Linux);

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI001", "cannot be read");
    }

    /// <summary>Verifies HPI001: an icon that declares no file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeclarationWithoutAFile_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Layout(IconSamples.Screen, """ "mark": { "tint": true } """, IconSamples.Mark));
        _ = folder.Bake(IconSamples.Linux);

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI001", "no \"file\"");
    }

    /// <summary>Verifies HPI002: a source file with no bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptySource_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, []);
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Bake(IconSamples.Linux);

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI002", "no bytes");
    }

    /// <summary>Verifies HPI003: a source no codec reads, whatever it is declared as.</summary>
    /// <param name="members">Members of the declaration.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(""", "kind": "svg" """)]
    [Arguments(""", "kind": "bitmap" """)]
    public async Task UndecodableSource_FailsTheBuild(string members)
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, "this is not a picture of any kind"u8.ToArray());
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, members));
        _ = folder.Bake(IconSamples.Linux);

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI003", "cannot be baked");
    }

    /// <summary>Verifies HPI004: a declaration the bake refuses, for sizes that are not valid and for a colour that follows the control in a picture that is not a mask.</summary>
    /// <param name="members">Members of the declaration.</param>
    /// <param name="fill">The SVG's fill.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(""", "sizes": [3] """, "#ff0000")]
    [Arguments(""", "sizes": [16, 16] """, "#ff0000")]
    [Arguments(""", "sizes": [16, 100000] """, "#ff0000")]
    [Arguments(""", "sizes": ["x"] """, "#ff0000")]
    [Arguments(""", "tint": false """, "currentColor")]
    public async Task RefusedDeclaration_FailsTheBuild(string members, string fill)
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(fill));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Layout(IconSamples.Screen, $$""" "mark": { "file": "mark.svg"{{members}} } """, IconSamples.Mark));
        _ = folder.Bake(IconSamples.Linux);

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI004", "cannot be baked");
    }

    /// <summary>Verifies HPI005: a control that shows an icon no layout declares.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownIconName_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Layout(IconSamples.Screen, """ "mark": { "file": "mark.svg" } """, IconSamples.Mark, "other"));
        _ = folder.Bake(IconSamples.Linux);

        var run = folder.Generate(BakeTarget.Vulkan);

        await ExpectFailure(run, "HPI005", "\"other\"");
    }

    /// <summary>Verifies HPI006: an icon with no bake, as when the project sets no end point for the bake to run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconWithoutABake_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));

        await ExpectFailure(folder.Generate(BakeTarget.Vulkan), "HPI006", "was not baked");
    }

    /// <summary>Verifies HPI006: a bake that does not hold the declared file, as when the declaration changed after the bake.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconTheBakeLeftOut_FailsTheBuild()
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        _ = folder.Write("mark2.svg", IconSamples.Svg(IconSamples.Red));
        var changed = new LayoutText(folder.Combine(IconFolder.HubLayout), IconSamples.Hub(IconSamples.Mark, "mark2.svg", string.Empty));
        var run = IconGeneratorRun.Run(
            BakeTarget.Vulkan,
            [changed, .. folder.Files().Where(static file => file.Path.EndsWith(".hpicons", StringComparison.Ordinal))],
            IconGeneratorRun.Compile(IconSamples.ScreenSource));

        await ExpectFailure(run, "HPI006", "was not baked");
    }

    /// <summary>Verifies HPI007: two layouts that give one name different pictures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameWithTwoPictures_FailsTheBuild()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write("other.svg", IconSamples.Svg(IconSamples.Red, 1));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Write(OtherLayout, IconSamples.Hub("Sample.OtherView", IconSamples.Mark, "other.svg", string.Empty));
        _ = folder.Bake(IconSamples.Linux);

        var run = folder.Generate(BakeTarget.Vulkan);

        await Assert.That(run.Ids).Contains("HPI007");
        await Assert.That(run.Problems.Single(static problem => problem.Id == "HPI007").GetMessage()).Contains("already a different picture");
    }

    /// <summary>Verifies that two layouts that give one name the same picture are not an error, and the data holds the picture once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameWithOnePicture_IsNotAnError()
    {
        using var folder = new IconFolder();
        _ = folder.Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = folder.Write(IconFolder.HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Write(OtherLayout, IconSamples.Hub("Sample.OtherView", IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = folder.Bake(IconSamples.Linux);

        var run = folder.Generate(BakeTarget.Vulkan);

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(Directory.GetFiles(folder.Manifests, "*.hpic").Length).IsEqualTo(1);
    }

    /// <summary>Verifies HPI008: baked bytes that are another end point's though the manifest says they are this one's, which the loader would refuse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BytesTheLoaderRefuses_FailTheBuild()
    {
        using var folder = new IconFolder();
        folder.WriteHub("Windows");
        var path = Directory.GetFiles(folder.Manifests, "*.hpicons")[0];
        var manifest = BakeManifest.Read(await File.ReadAllTextAsync(path))!;
        await File.WriteAllTextAsync(path, (manifest with { EndPoint = IconSamples.Linux }).Write());

        var run = folder.Generate(BakeTarget.Vulkan);

        await Assert.That(run.Ids).Contains("HPI008");
        await Assert.That(run.ScreenSource).IsEmpty();
    }

    /// <summary>Verifies HPI008: baked bytes that are not Base64, or not a baked icon.</summary>
    /// <param name="text">What the manifest holds in place of the bytes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("not-base-64!")]
    [Arguments("AAAAAAAA")]
    public async Task DamagedBytes_FailTheBuild(string text)
    {
        using var folder = new IconFolder();
        folder.WriteHub(IconSamples.Linux);
        var path = Directory.GetFiles(folder.Manifests, "*.hpicons")[0];
        var manifest = BakeManifest.Read(await File.ReadAllTextAsync(path))!;
        var damaged = manifest with { Entries = new([manifest.Entries[0] with { Text = text }]) };
        await File.WriteAllTextAsync(path, damaged.Write());

        var run = folder.Generate(BakeTarget.Vulkan);

        await Assert.That(run.Ids).Contains("HPI008");
    }

    /// <summary>Checks that a run failed the build with a rule at a place in the layout, and wrote no registration.</summary>
    /// <param name="run">The run.</param>
    /// <param name="rule">The rule expected.</param>
    /// <param name="message">Text the message holds.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    private static async Task ExpectFailure(IconRun run, string rule, string message)
    {
        var problem = run.Problems.First(candidate => candidate.Id == rule);

        await Assert.That(problem.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(problem.GetMessage()).Contains(message);
        await Assert.That(problem.Location.GetLineSpan().Path).EndsWith(IconFolder.HubLayout);
        await Assert.That(problem.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(0);
        await Assert.That(run.AllSource).IsEmpty();
    }
}
