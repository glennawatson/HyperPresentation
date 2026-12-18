// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that a project's own elements have their declared limits and init-only properties honoured.</summary>
public sealed class DeclaredLimitTests
{
    /// <summary>An element of the project's own, its values marked with limits of several kinds, and a panel with other Adds.</summary>
    private const string Own = """
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.Elements;

        namespace Sample;

        public sealed partial class Gauge : IGenerated
        {
            [Range(1, 9)] public int Level { get; set; }
            [Range(typeof(int), "1", "9")] public int Text { get; set; }
            [Range(0, 1)] public bool Flag { get; set; }
            [Range(0, 1)] public string Word { get; set; } = "";
            [Required, StringLength(4)] public string Short { get; set; } = "";
            [StringLength(4, MinimumLength = 2, ErrorMessage = "two")] public string Code { get; set; } = "ab";
            public string Key { get; init; } = "";
            [StringLength(4, ErrorMessage = "long")] public string Name4 { get; set; } = "";
            public System.Memory<int> Numbers { get; set; }
            public Memory<int> Mine { get; set; }
        }

        public struct Memory<T>
        {
        }

        public sealed class Bag
        {
            public void Add(string text) { }
            public void Add() { }
            public void Take(__arglist) { }
        }

        public sealed partial class Tray : IGenerated, IPanel
        {
            public void Add(string text) { }
        }
        """;

    /// <summary>Verifies an init-only property of a project's element is set as the element is made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InitOnlyProperty_IsSetAsTheElementIsMade()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Sample.Gauge", "level": 2, "key": "k", "short": "s" }"""), GeneratorRun.Model, Own);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("Gauge { Key = \"k\", Level = 2, Short = \"s\" };");
    }

    /// <summary>Verifies an array is written into memory of the framework, and not into a type that only has its name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyTheFrameworksMemory_TakesAList()
    {
        var taken = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Sample.Gauge", "short": "s", "numbers": [ 1 ] }"""), GeneratorRun.Model, Own);
        var refused = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Sample.Gauge", "short": "s", "mine": [ 1 ] }"""), GeneratorRun.Model, Own);

        await Assert.That(taken.Errors).IsEmpty();
        await Assert.That(taken.Ids).IsEmpty();
        await Assert.That(refused.Ids).IsEquivalentTo(["HUI005"]);
    }

    /// <summary>Verifies the limits of the validation attributes are applied, and values they take are left alone.</summary>
    /// <param name="statement">The statement.</param>
    /// <param name="reported">The number of problems.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("new Gauge { Level = 10 };", 1)]
    [Arguments("new Gauge { Code = \"a\" };", 1)]
    [Arguments("new Gauge { Text = 99, Short = \"\" };", 2)]
    [Arguments("new Gauge { Text = 5, Flag = true, Word = \"w\", Short = \"s\", Name4 = \"\" };", 0)]
    public async Task DeclaredAttributes_AreApplied(string statement, int reported) => await Assert.That((await Ids(statement)).Count).IsEqualTo(reported);

    /// <summary>Verifies the static panel helper is followed, and a parameter counts as an element held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StaticAddOfAParameter_IsFollowed() =>
        await Assert.That(await Ids("var a = new Column(); Panels.Add(a, given); Panels.Add(a, given);")).IsEquivalentTo(["HUI102"]);

    /// <summary>Verifies an Add that puts no element in a panel is left alone.</summary>
    /// <param name="statement">The statement.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("var bag = new Bag(); var word = \"w\"; bag.Add(word); bag.Add(word); bag.Add(); bag.Add();")]
    [Arguments("var tray = new Tray(); var word = \"w\"; tray.Add(word); tray.Add(word);")]
    [Arguments("var a = new Column(); a.Add(new Label()); var x = 1; x = 2;")]
    [Arguments("new Bag().Take(__arglist(1));")]
    public async Task OtherAdds_AreLeftAlone(string statement) => await Assert.That(await Ids(statement)).IsEmpty();

    /// <summary>Verifies a layout cut off inside an object is reported as not being JSON, not read past its end.</summary>
    /// <param name="end">What the text ends with.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("\"x")]
    [Arguments("/")]
    [Arguments("// note")]
    [Arguments("/* note")]
    public async Task ObjectCutOff_IsNotJson(string end)
    {
        var outcome = await GeneratorRun.Run($$"""{ "class": "Sample.View", "root": { "type": "Chart", "plot": {{{end}}""", GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI001"]);
    }

    /// <summary>Runs the usage analyzer over statements that use the project's own types.</summary>
    /// <param name="statements">The statements.</param>
    /// <returns>The ids reported.</returns>
    private static async Task<IReadOnlyList<string>> Ids(string statements)
    {
        const string Start = "using HyperPresentation.Controls.Elements; namespace Sample; public static class Use { public static void Run(Label given) { ";
        var compilation = GeneratorRun.Compile(Own, $"{Start}{statements} }} }}");

        var reported = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();
        return [.. reported.Where(static problem => problem.Severity != DiagnosticSeverity.Hidden).Select(static problem => problem.Id)];
    }
}
