// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using Entry = EndPointGenerator::HyperPresentation.Icons.ManifestEntry;
using Manifest = EndPointGenerator::HyperPresentation.Icons.BakeManifest;
using Planner = EndPointGenerator::HyperPresentation.Icons.Generator.IconPlanner;
using ScanResult = EndPointGenerator::HyperPresentation.Icons.Generator.LayoutScan;
using Scanner = EndPointGenerator::HyperPresentation.Icons.Generator.IconScanner;
using ScreenResult = EndPointGenerator::HyperPresentation.Icons.Generator.ScreenPlan;
using Status = EndPointGenerator::HyperPresentation.Icons.BakeStatus;
using Target = EndPointGenerator::HyperPresentation.Controls.Icons.BakeTarget;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the plan of one screen's icons: what is needed, what is wrong, and what two screens say of one name.</summary>
public sealed class IconPlannerTests
{
    /// <summary>The path of the layout.</summary>
    private const string Path = "/project/Hub.ui.json";

    /// <summary>The space around the sample's square, as the sample's own picture has it.</summary>
    private const int MarginOfSquare = 4;

    /// <summary>The side of the sample's baked picture.</summary>
    private const int SampleSide = 16;

    /// <summary>Verifies that a good layout is planned with a registration and its needs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plan_AGoodLayout_HasARegistration()
    {
        var plan = Plan(HubLayout(), BakedEntry(IconSamples.Mark, IconSamples.MarkFile))!;

        await Assert.That(plan.Problems.Length).IsEqualTo(0);
        await Assert.That(plan.Needs.Length).IsEqualTo(1);
        await Assert.That(plan.HintName).IsEqualTo("Sample.HubView.icons.g.cs");
        await Assert.That(plan.Source).Contains("partial class HubView");
        await Assert.That(plan.Source).Contains($"\"{plan.Needs[0].Id}\"");
    }

    /// <summary>Verifies that a layout that names a name twice declares it once, and that a layout with nothing declared makes no registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plan_Duplicates_AreTakenOnce()
    {
        var layout = IconSamples.Layout(IconSamples.Screen, """ "mark": { "file": "mark.svg" }, "mark": { "file": "mark.svg" } """, IconSamples.Mark);

        var plan = Plan(layout, BakedEntry(IconSamples.Mark, IconSamples.MarkFile))!;
        var unknown = Planner.Plan(Scan(IconSamples.Layout(IconSamples.Screen, string.Empty, string.Empty)), null, Target.Vulkan);

        await Assert.That(plan.Needs.Length).IsEqualTo(1);
        await Assert.That(Scanner.Scan(Path, IconSamples.Layout(IconSamples.Screen, string.Empty))).IsNull();
        await Assert.That(unknown.Problems.Single().Id).IsEqualTo(Planner.UnknownNameId);
        await Assert.That(unknown.Source).IsEmpty();
    }

    /// <summary>Verifies that two plans that need a name as the same picture are no conflict, and as different ones are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Conflicts_FindsNamesWithTwoPictures()
    {
        var red = Plan(HubLayout(), BakedEntry(IconSamples.Mark, IconSamples.MarkFile))!;
        var same = Plan(HubLayout(), BakedEntry(IconSamples.Mark, IconSamples.MarkFile))!;
        var other = Plan(HubLayout(), BakedEntry(IconSamples.Mark, IconSamples.MarkFile, 1))!;

        await Assert.That(Planner.Conflicts([red, same])).IsEmpty();
        await Assert.That(Planner.Conflicts([red, other]).Single().Id).IsEqualTo(Planner.ConflictId);
    }

    /// <summary>Verifies that an icon's own version for an end point is the one planned: the declaration's file for that end point is the bake it looks for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plan_APlatformsOwnFile_IsTheBakeLookedFor()
    {
        const string platforms = """ "mark": { "file": "mark.svg", "platforms": { "Linux": { "file": "linux.svg" }, "MacOS": { "file": "mac.svg" } } } """;
        var layout = IconSamples.Layout(IconSamples.Screen, platforms, IconSamples.Mark);

        var own = Plan(layout, BakedEntry(IconSamples.Mark, "linux.svg"))!;
        var shared = Plan(layout, BakedEntry(IconSamples.Mark, IconSamples.MarkFile))!;

        await Assert.That(own.Problems.Length).IsEqualTo(0);
        await Assert.That(shared.Problems.Single().Id).IsEqualTo(Planner.NotBakedId);
    }

    /// <summary>Verifies the rule of each fault: the bake's status gives its rule, and bytes the loader would refuse are told from a source that was not baked.</summary>
    /// <param name="status">The name of the bake's status.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Missing", "HPI001")]
    [Arguments("Empty", "HPI002")]
    [Arguments("Undecodable", "HPI003")]
    [Arguments("Refused", "HPI004")]
    public async Task Plan_ABakeThatFailed_GivesItsRule(string status, string rule)
    {
        var entry = new Entry(IconSamples.Mark, IconSamples.MarkFile, Enum.Parse<Status>(status), "why");

        var plan = Plan(HubLayout(), entry)!;

        await Assert.That(plan.Problems.Single().Id).IsEqualTo(rule);
        await Assert.That(plan.Source).IsEmpty();
        await Assert.That(plan.HintName).IsEmpty();
    }

    /// <summary>Verifies that a baked entry whose text is not Base64, or not a baked icon, is reported as bytes the loader would refuse.</summary>
    /// <param name="text">The entry's text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("not base64!")]
    [Arguments("AAECAw==")]
    public async Task Plan_ABakedEntryTheLoaderWouldRefuse_IsReported(string text)
    {
        var plan = Plan(HubLayout(), new(IconSamples.Mark, IconSamples.MarkFile, Status.Baked, text))!;

        await Assert.That(plan.Problems.Single().Id).IsEqualTo(Planner.NotLoadableId);
        await Assert.That(plan.Source).IsEmpty();
    }

    /// <summary>Verifies that an icon declared with no file is reported with the rule of a missing file, whatever the bake holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plan_ADeclarationWithoutAFile_IsReported()
    {
        var layout = IconSamples.Layout(IconSamples.Screen, """ "mark": { "kind": "svg" } """, IconSamples.Mark);

        var plan = Plan(layout, BakedEntry(IconSamples.Mark, string.Empty))!;

        await Assert.That(plan.Problems.Single().Id).IsEqualTo(Planner.MissingId);
    }

    /// <summary>Verifies that a layout is planned without a manifest, which reports that nothing was baked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plan_WithoutAManifest_ReportsNotBaked()
    {
        var plan = Plan(HubLayout(), null)!;

        await Assert.That(plan.Problems.Single().Id).IsEqualTo(Planner.NotBakedId);
    }

    /// <summary>Verifies that a bake of another name, or of the same name from another file, is not the bake of the icon.</summary>
    /// <param name="name">The name the entry has.</param>
    /// <param name="file">The file the entry has.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("other", "mark.svg")]
    [Arguments("mark", "other.svg")]
    public async Task Plan_AnEntryOfAnotherNameOrFile_IsNotTheIcon(string name, string file)
    {
        var plan = Plan(HubLayout(), BakedEntry(name, file))!;

        await Assert.That(plan.Problems.Single().Id).IsEqualTo(Planner.NotBakedId);
    }

    /// <summary>Makes a layout of the sample screen with the icon.</summary>
    /// <returns>The layout.</returns>
    private static string HubLayout() => IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty);

    /// <summary>Scans a layout.</summary>
    /// <param name="layout">The layout's text.</param>
    /// <returns>The scan.</returns>
    private static ScanResult Scan(string layout) => Scanner.Scan(Path, layout)!;

    /// <summary>Plans a layout against a manifest of one entry.</summary>
    /// <param name="layout">The layout's text.</param>
    /// <param name="entry">The entry, or <see langword="null"/> for a bake that left it out.</param>
    /// <returns>The plan.</returns>
    private static ScreenResult? Plan(string layout, Entry? entry)
    {
        var manifest = entry is null ? null : new Manifest(Path, IconSamples.Linux, new([entry]));
        return Planner.Plan(Scan(layout), manifest, Target.Vulkan);
    }

    /// <summary>Bakes the sample icon the build's way and writes its entry.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The icon's file.</param>
    /// <returns>The entry.</returns>
    private static Entry BakedEntry(string name, string file) => BakedEntry(name, file, MarginOfSquare);

    /// <summary>Writes the entry of a baked sample icon with a margin.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The icon's file.</param>
    /// <param name="margin">The space around the sample's square, to make a different picture.</param>
    /// <returns>The entry.</returns>
    private static Entry BakedEntry(string name, string file, int margin)
    {
        var baked = BakedIconBytes.Mask(HyperPresentation.Controls.Icons.BakeTarget.Vulkan, [SampleSide], (_, x, y) => x >= margin && y >= margin ? byte.MaxValue : (byte)0);
        return new(name, file, Status.Baked, Convert.ToBase64String(baked));
    }
}
