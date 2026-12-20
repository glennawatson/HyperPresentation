// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Icons.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the generator of one end point, run as a build runs it: which layouts and manifests it reads, what it writes for a screen, and what it reports.</summary>
public sealed class OwnEndPointGeneratorTests
{
    /// <summary>The path of the layout.</summary>
    private const string LayoutPath = "/project/Hub.ui.json";

    /// <summary>The path of the manifest.</summary>
    private const string ManifestPath = "/project/obj/Hub.ui.json.hpicons";

    /// <summary>The path of the other layout.</summary>
    private const string OtherLayoutPath = "/project/Other.ui.json";

    /// <summary>The path of the other layout's manifest.</summary>
    private const string OtherManifestPath = "/project/obj/Other.ui.json.hpicons";

    /// <summary>The class of the other layout's screen.</summary>
    private const string OtherScreen = "Sample.OtherView";

    /// <summary>The smaller side the sample icon is baked at.</summary>
    private const int SmallSide = 16;

    /// <summary>The larger side the sample icon is baked at.</summary>
    private const int LargeSide = 24;

    /// <summary>The space left clear around the sample icon's picture.</summary>
    private const int Margin = 1;

    /// <summary>The space left clear around the picture that is not the sample icon's.</summary>
    private const int OtherMargin = 2;

    /// <summary>A layout that shows an icon it never declares, beside one it does.</summary>
    private const string UsesAnUndeclaredName = """
        { "class": "Sample.HubView", "icons": { "mark": { "file": "mark.svg" } },
          "root": { "type": "Column", "children": [ { "type": "ToolButton", "iconName": "mark" }, { "type": "ToolButton", "iconName": "gone" } ] } }
        """;

    /// <summary>The C# of the other layout's screen.</summary>
    private const string OtherScreenSource = """
        namespace Sample;

        public sealed partial class OtherView
        {
            public static global::HyperPresentation.Controls.Icons.BakedScreen Screen() => BakedIcons();
        }
        """;

    /// <summary>Verifies that a layout whose icon was baked gets the registration of its screen for the end point's format, which compiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_ForALayoutWithItsBake_RegistersTheScreen()
    {
        var run = OwnGeneratorRun.Run(Files(HubLayout(), Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin))), OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.ScreenSource).Contains($"BakeTarget.{OwnEndPoint.Target}");
        await Assert.That(run.CompileErrors).IsEmpty();
    }

    /// <summary>Verifies that a project that opts out of baking, by the exact value <c>false</c> in any case and with spaces around it, gets nothing and nothing is reported.</summary>
    /// <param name="setting">The value of the opt out.</param>
    /// <param name="registered">Whether the screen is still registered.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("false", false)]
    [Arguments(" FALSE ", false)]
    [Arguments("true", true)]
    [Arguments("", true)]
    public async Task Generator_WithTheOptOut_WritesNothing(string setting, bool registered)
    {
        var files = Files(HubLayout(), Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin)));

        var run = OwnGeneratorRun.Run(files, IconSamples.OptOut(setting), OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.ScreenSource.Length > 0).IsEqualTo(registered);
        await Assert.That(run.Ids).IsEmpty();
    }

    /// <summary>Verifies that a layout without a bake reports that its icon was not baked, and gives it no registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_WithoutABake_ReportsTheIconNotBaked()
    {
        var run = OwnGeneratorRun.Run([HubLayout()], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEquivalentTo([IconPlanner.NotBakedId]);
        await Assert.That(run.ScreenSource).IsEmpty();
    }

    /// <summary>Verifies that a manifest another layout's or another end point's bake wrote is not taken for this layout's.</summary>
    /// <param name="layout">The layout path the manifest names.</param>
    /// <param name="endPoint">The end point the manifest names.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("/project/Elsewhere.ui.json", OwnEndPoint.Name)]
    [Arguments(LayoutPath, "Plan9")]
    public async Task Generator_ForAManifestOfAnotherLayoutOrEndPoint_ReportsTheIconNotBaked(string layout, string endPoint)
    {
        var manifest = new BakeManifest(layout, endPoint, new([new(IconSamples.Mark, IconSamples.MarkFile, BakeStatus.Baked, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin).Text)]));

        var run = OwnGeneratorRun.Run([HubLayout(), new LayoutText(ManifestPath, manifest.Write())], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEquivalentTo([IconPlanner.NotBakedId]);
    }

    /// <summary>Verifies that layout paths are matched to manifests without regard to case.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_MatchesLayoutPathsWithoutRegardToCase()
    {
        var manifest = new BakeManifest(LayoutPath.ToUpperInvariant(), OwnEndPoint.Name.ToUpperInvariant(), new([Baked(IconSamples.Mark, IconSamples.MarkFile, Margin)]));

        var run = OwnGeneratorRun.Run([HubLayout(), new LayoutText(ManifestPath, manifest.Write())], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.ScreenSource).IsNotEmpty();
    }

    /// <summary>Verifies that a layout or a manifest the compiler cannot read, and a file that is neither, are passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_UnreadableAndOtherFiles_AreLeftOut()
    {
        var manifest = Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin));
        var compilation = OwnGeneratorRun.Compile(IconSamples.ScreenSource);
        var notes = new LayoutText("/project/notes.txt", IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));

        var noLayout = OwnGeneratorRun.Run([new UnreadableFile(LayoutPath), manifest, notes], compilation);
        var noManifest = OwnGeneratorRun.Run([HubLayout(), new UnreadableFile(ManifestPath)], compilation);

        await Assert.That(noLayout.Ids).IsEmpty();
        await Assert.That(noLayout.ScreenSource).IsEmpty();
        await Assert.That(noManifest.Ids).IsEquivalentTo([IconPlanner.NotBakedId]);
    }

    /// <summary>Verifies that a layout with no icon is not scanned, so its screen gets nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_ForALayoutWithoutIcons_WritesNothing()
    {
        var plain = new LayoutText(LayoutPath, """{ "class": "Sample.HubView", "root": { "type": "Column" } }""");

        var run = OwnGeneratorRun.Run([plain], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEmpty();
        await Assert.That(run.ScreenSource).IsEmpty();
    }

    /// <summary>Verifies the rule reported for an icon the bake could not make, and for baked bytes the loader would refuse.</summary>
    /// <param name="text">The text of the manifest entry.</param>
    /// <param name="status">The entry's status.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("the file cannot be read", BakeStatus.Missing, "HPI001")]
    [Arguments("the file has no bytes", BakeStatus.Empty, "HPI002")]
    [Arguments("not a picture", BakeStatus.Undecodable, "HPI003")]
    [Arguments("refused", BakeStatus.Refused, "HPI004")]
    [Arguments("AAECAw==", BakeStatus.Baked, "HPI008")]
    public async Task Generator_ForABakeThatFailed_ReportsItsRule(string text, BakeStatus status, string rule)
    {
        var manifest = Manifest(LayoutPath, new(IconSamples.Mark, IconSamples.MarkFile, status, text));

        var run = OwnGeneratorRun.Run([HubLayout(), manifest], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).IsEquivalentTo([rule]);
        await Assert.That(run.ScreenSource).IsEmpty();
    }

    /// <summary>Verifies that an icon declared with no file, and a name used and never declared, are reported.</summary>
    /// <param name="layout">The layout's text.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Sample.HubView", "icons": { "mark": { "kind": "svg" } }, "root": { "type": "ToolButton", "iconName": "mark" } }""", "HPI001")]
    [Arguments(UsesAnUndeclaredName, "HPI005")]
    public async Task Generator_ForAMistakeInTheLayout_ReportsItsRule(string layout, string rule)
    {
        var manifest = Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin));

        var run = OwnGeneratorRun.Run([new LayoutText(LayoutPath, layout), manifest], OwnGeneratorRun.Compile(IconSamples.ScreenSource));

        await Assert.That(run.Ids).Contains(rule);
        await Assert.That(run.Problems[0].Location.GetLineSpan().Path).IsEqualTo(LayoutPath);
    }

    /// <summary>Verifies that two screens that give one name different pictures are reported, and two that give it the same picture are not.</summary>
    /// <param name="conflicts">Whether the other screen's picture is not the first screen's, so a conflict is reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Generator_ForTwoScreensThatShareAName_ReportsOnlyDifferentPictures(bool conflicts)
    {
        var hub = Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin));
        var otherPicture = Baked(IconSamples.Mark, IconSamples.MarkFile, conflicts ? OtherMargin : Margin);
        var other = new LayoutText(OtherManifestPath, new BakeManifest(OtherLayoutPath, OwnEndPoint.Name, new([otherPicture])).Write());
        var otherLayout = new LayoutText(OtherLayoutPath, IconSamples.Hub(OtherScreen, IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        var compilation = OwnGeneratorRun.Add(OwnGeneratorRun.Compile(IconSamples.ScreenSource), OtherScreenSource);

        var run = OwnGeneratorRun.Run([HubLayout(), hub, otherLayout, other], compilation);

        await Assert.That(run.Ids.Contains(IconPlanner.ConflictId)).IsEqualTo(conflicts);
        await Assert.That(run.ScreenSource).Contains("OtherView");
    }

    /// <summary>Verifies that a change to an icon's bake writes the screen again, and that nothing changing leaves the screen as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generator_ForAChangedBake_WritesTheScreenAgain()
    {
        var first = Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, Margin));
        var second = Manifest(LayoutPath, Baked(IconSamples.Mark, IconSamples.MarkFile, OtherMargin));
        var compilation = OwnGeneratorRun.Compile(IconSamples.ScreenSource);
        var before = OwnGeneratorRun.Run([HubLayout(), first], compilation);

        var same = OwnGeneratorRun.Again(before, [], [], compilation);
        var changed = OwnGeneratorRun.Again(before, [first], [second], compilation);

        await Assert.That(same.ScreenSource).IsEqualTo(before.ScreenSource);
        await Assert.That(changed.ScreenSource).IsNotEqualTo(before.ScreenSource);
        await Assert.That(changed.Ids).IsEmpty();
    }

    /// <summary>Makes the layout of the sample screen, with one icon.</summary>
    /// <returns>The layout.</returns>
    private static LayoutText HubLayout() => new(LayoutPath, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));

    /// <summary>Makes the files of a layout and its manifest.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="manifest">The manifest.</param>
    /// <returns>The files.</returns>
    private static AdditionalText[] Files(LayoutText layout, LayoutText manifest) => [layout, manifest];

    /// <summary>Makes the manifest of a layout's bake, with one entry.</summary>
    /// <param name="layout">The layout's path.</param>
    /// <param name="entry">The entry.</param>
    /// <returns>The manifest file.</returns>
    private static LayoutText Manifest(string layout, ManifestEntry entry) => new(ManifestPath, new BakeManifest(layout, OwnEndPoint.Name, new([entry])).Write());

    /// <summary>Makes the entry of an icon baked in the end point's format.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The icon's file.</param>
    /// <param name="margin">The space left clear around the picture, to make a different picture of each.</param>
    /// <returns>The entry.</returns>
    private static ManifestEntry Baked(string name, string file, int margin)
    {
        var baked = BakedIconBytes.Mask(OwnEndPoint.Target, [SmallSide, LargeSide], (_, x, y) => x >= margin && y >= margin ? byte.MaxValue : (byte)0);
        return new(name, file, BakeStatus.Baked, Convert.ToBase64String(baked));
    }
}
