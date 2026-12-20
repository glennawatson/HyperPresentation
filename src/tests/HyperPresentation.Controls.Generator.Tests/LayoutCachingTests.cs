// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the layout generator's pipeline caches: every value between its steps compares by value, so an edit that changes no
/// layout's result writes nothing again, and an edit to one layout rewrites only that layout.
/// </summary>
public sealed class LayoutCachingTests
{
    /// <summary>The step that reads each layout.</summary>
    private const string Results = "LayoutSpecs";

    /// <summary>The path of the item layout.</summary>
    private const string ItemPath = "/project/Views/Item.ui.json";

    /// <summary>The path of a layout the catalogue cannot read.</summary>
    private const string Unreadable = "/x.ui.json";

    /// <summary>Verifies that an unrelated edit leaves every layout's result and output cached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedEdit_WritesNothingAgain()
    {
        var compilation = GeneratorRun.Compile(BindingSamples.Models);
        var driver = Driver(Files(BindingSamples.ItemLayout)).RunGenerators(compilation);

        var unrelated = CSharpSyntaxTree.ParseText("namespace Other; public sealed class Unrelated { }", (CSharpParseOptions)compilation.SyntaxTrees.First().Options);
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(unrelated));
        var run = driver.GetRunResult().Results[0];

        await Assert.That(Reasons(run.TrackedSteps[Results])).IsEquivalentTo([IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Unchanged]);
        await Assert.That(Reasons(run.TrackedOutputSteps["SourceOutput"])).DoesNotContain(IncrementalStepRunReason.Modified);
        await Assert.That(Reasons(run.TrackedOutputSteps["SourceOutput"])).DoesNotContain(IncrementalStepRunReason.New);
    }

    /// <summary>Verifies that editing one layout changes only that layout's result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutEdit_ChangesOnlyThatLayout()
    {
        var compilation = GeneratorRun.Compile(BindingSamples.Models);
        var files = Files(BindingSamples.ItemLayout);
        var driver = Driver(files).RunGenerators(compilation);
        var edited = new LayoutText(ItemPath, BindingSamples.ItemLayout.Replace("TabPage", "Column", StringComparison.Ordinal));

        driver = driver.ReplaceAdditionalText(files[1], edited).RunGenerators(compilation);
        var run = driver.GetRunResult().Results[0];

        var reasons = Reasons(run.TrackedSteps[Results]);

        // The hub's inputs did not change, so its step is cached or rerun to the same result; only the item's result changes.
        await Assert.That(reasons.Count(static reason => reason == IncrementalStepRunReason.Modified)).IsEqualTo(1);
        await Assert.That(reasons).DoesNotContain(IncrementalStepRunReason.New);
    }

    /// <summary>Verifies that the frozen results compare by value, so equal layouts read twice give equal results.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadTwice_GivesEqualResults()
    {
        var symbols = KnownSymbols.From(GeneratorRun.Compile(BindingSamples.Models));
        var file = new LayoutFile(ItemPath, BindingSamples.ItemLayout);
        var broken = new LayoutFile("/project/Views/Broken.ui.json", """{ "class": "Sample.Broken", "root": { "type": "Nowhere" } }""");
        LayoutView[] catalog = [LayoutCatalog.Read(file)!, LayoutCatalog.Read(broken)!];

        var first = LayoutReader.Read(file, symbols, catalog, string.Empty, CancellationToken.None);
        var second = LayoutReader.Read(file, symbols, catalog, string.Empty, CancellationToken.None);
        var failed = LayoutReader.Read(broken, symbols, catalog, string.Empty, CancellationToken.None);

        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(failed).IsEqualTo(LayoutReader.Read(broken, symbols, catalog, string.Empty, CancellationToken.None));
        await Assert.That(failed).IsNotEqualTo(first);
        await Assert.That(first.Spec).IsNotNull();
        await Assert.That(first.Unfinished).IsNull();
        await Assert.That(failed.Spec).IsNull();
        await Assert.That(failed.Unfinished!.FullName).IsEqualTo("Sample.Broken");
        await Assert.That(ArrayComparer<LayoutView>.Instance.Equals(catalog, [LayoutCatalog.Read(file)!, LayoutCatalog.Read(broken)!])).IsTrue();
        await Assert.That(ArrayComparer<LayoutView>.Instance.Equals(catalog, [])).IsFalse();
        await Assert.That(LayoutCatalog.Read(new(Unreadable, "[]"))).IsNull();
        await Assert.That(LayoutCatalog.Read(new(Unreadable, "{ \"class\": "))).IsNull();
        await Assert.That(LayoutCatalog.Read(new(Unreadable, "{ }"))).IsNull();
    }

    /// <summary>Verifies that a layout with a theme reads to equal results twice, and a different theme makes a different result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThemeLayout_ReadTwice_GivesEqualResults()
    {
        var symbols = KnownSymbols.From(GeneratorRun.Compile(BindingSamples.Models));
        var dark = new LayoutFile("/project/Views/Dark.ui.json", """{ "class": "Sample.DarkView", "theme": "dark", "root": { "type": "Column" } }""");
        var light = new LayoutFile("/project/Views/Dark.ui.json", """{ "class": "Sample.DarkView", "theme": "light", "root": { "type": "Column" } }""");

        var first = LayoutReader.Read(dark, symbols, [], string.Empty, CancellationToken.None);
        var second = LayoutReader.Read(dark, symbols, [], string.Empty, CancellationToken.None);
        var other = LayoutReader.Read(light, symbols, [], string.Empty, CancellationToken.None);

        await Assert.That(first.Spec).IsNotNull();
        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(other).IsNotEqualTo(first);
    }

    /// <summary>Makes the hub and item layouts.</summary>
    /// <param name="item">The item layout's text.</param>
    /// <returns>The files.</returns>
    private static AdditionalText[] Files(string item) =>
    [
        new LayoutText(BindingSamples.HubPath, BindingSamples.Hub("""{ "type": "Column", "contentView": "Current" }""", "[]")),
        new LayoutText(ItemPath, item),
    ];

    /// <summary>Makes a driver that tracks the generator's steps.</summary>
    /// <param name="files">The layout files.</param>
    /// <returns>The driver.</returns>
    private static CSharpGeneratorDriver Driver(AdditionalText[] files) => CSharpGeneratorDriver.Create(
        [new LayoutGenerator().AsSourceGenerator()],
        files,
        new(LanguageVersion.Preview),
        driverOptions: new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    /// <summary>Gets the reasons the outputs of a step's runs were made.</summary>
    /// <param name="steps">The step's runs.</param>
    /// <returns>The reasons.</returns>
    private static List<IncrementalStepRunReason> Reasons(IEnumerable<IncrementalGeneratorRunStep> steps) =>
        [.. steps.SelectMany(static step => step.Outputs).Select(static output => output.Reason)];
}
