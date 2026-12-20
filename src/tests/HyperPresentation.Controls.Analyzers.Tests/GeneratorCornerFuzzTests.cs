// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Linq;
using CsCheck;
using HyperPresentation.Controls.Generator;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Fuzzes the names, method shapes, number checks and file chooser settings the generator refuses.</summary>
public sealed class GeneratorCornerFuzzTests
{
    /// <summary>The longest generated name.</summary>
    private const int LongestName = 8;

    /// <summary>The most parameters of a generated method.</summary>
    private const int MostParameters = 2;

    /// <summary>Gets the names the generated view uses itself.</summary>
    private static HashSet<string> Reserved { get; } = ["Content", "Build", "Bind", HookReader.Built, HookReader.Bound];

    /// <summary>Gets how a parameter is passed.</summary>
    private static string[] Passing { get; } = [string.Empty, "in ", "ref ", "out "];

    /// <summary>Gets the members of a tab view whose order matters.</summary>
    private static string[] TabMembers { get; } = ["\"itemViews\": \"Items\"", "\"closeRequested\": \"Close\""];

    /// <summary>Gets the members of a tree's item a layout may name as its children.</summary>
    private static string[] TreeChildren { get; } = ["Children", "Names", "Count"];

    /// <summary>Verifies that only the names the view uses itself are reserved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_IsReservedOnlyWhenTheViewUsesIt()
    {
        var checkedCases = 0;
        var name = Gen.OneOf(Gen.OneOf("Content", "Build", "Bind", HookReader.Built, HookReader.Bound), Gen.String[0, LongestName]);
        name.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Generator.Names.IsReserved(text) == Reserved.Contains(text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a number is written only when it parsed to a finite value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParsedNumber_FitsOnlyWhenFinite()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Double.Special).Sample(
            (parsed, number) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ValueReader.Fits(parsed, number) == (parsed && !double.IsInfinity(number));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a method is run for an opened row only when it can be called with the row by value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMethodShape_IsRunOnlyWhenItCanBeCalled()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, Passing.Length - 1], Gen.Bool, Gen.Int[0, MostParameters]).SampleAsync(
            async (passing, generic, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var parameters = new string[count];
                for (var i = 0; i < count; i++)
                {
                    parameters[i] = $"{Passing[passing]}{(generic ? "T" : "Row")} row{i}";
                }

                var assigns = Passing[passing] == "out " ? "row0 = default!; row1 = default!;" : string.Empty;
                var statements = count == MostParameters ? assigns : assigns.Replace(" row1 = default!;", string.Empty, StringComparison.Ordinal);
                var source = $$"""
                    namespace Sample;

                    public sealed class Row { public string Title { get; set; } = ""; }

                    public sealed class Model
                    {
                        public System.Collections.Generic.List<Row> Items { get; } = new();
                        public void Take{{(generic ? "<T>" : string.Empty)}}({{string.Join(", ", parameters)}}) { {{(count == 0 ? string.Empty : statements)}} }
                    }
                    """;
                const string Layout = """
                    { "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "ListView", "itemList": { "bind": "Items", "activated": "Take" } } }
                    """;
                var outcome = await AnalyzerRun.Run(Layout, source);

                // A method is called with the row when it takes just the one, by value or read only reference.
                return outcome.GeneratorProblems.IsEmpty && outcome.Ids.Count == 0 == (count == 1 && !generic && passing <= 1);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any names and binding modes of sibling labels are read without the generator failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNamesAndModes_AreReadWithoutFailing()
    {
        var checkedCases = 0;
        var member = Gen.OneOf(
            "\"name\": \"first\"",
            "\"name\": \"second\"",
            "\"name\": 3",
            "\"text\": { \"bind\": \"Title\", \"mode\": 3 }",
            "\"text\": { \"bind\": \"Title\", \"mode\": \"oneWay\" }",
            "\"text\": { \"bind\": \"Title\", \"mode\": \"sideways\" }");
        await member.Array[1, MostParameters + 1].SampleAsync(
            async members =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var labels = string.Join(", ", members.Select(static value => $$"""{ "type": "Label", {{value}} }"""));
                var layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "Column", "children": [ {{labels}} ] } }""";
                var outcome = await AnalyzerRun.Run(layout, "namespace Sample; public sealed class Model { public string Title { get; set; } = \"\"; }");
                return outcome.GeneratorProblems.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a layout naming its class any number of times is read without the generator failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRepeatedClass_IsReadWithoutFailing()
    {
        var checkedCases = 0;
        var name = Gen.OneOf("\"Sample.First\"", "\"Sample.Second\"", "\"Second\"", "\"1bad\"", "3");
        await name.Array[1, MostParameters + 1].SampleAsync(
            async names =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var classes = string.Join(", ", names.Select(static value => $"\"class\": {value}"));
                var layout = $$"""{ {{classes}}, "root": { "type": "Column" } }""";
                var outcome = await AnalyzerRun.Run(layout);
                return outcome.GeneratorProblems.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that item views are refused only after a signal, and a tree's children only when they are not its items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrderAndChildren_AreRefusedOnlyWhenTheyDoNotFit()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Shuffle(TabMembers), Gen.Shuffle(TreeChildren)).SampleAsync(
            async (order, names) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tabs = await AnalyzerRun.RunHub(BindingSamples.Hub($$"""{ "type": "TabView", {{string.Join(", ", order)}} }""", "[]"));
                var right = tabs.Ids.Contains("HUI028") == order[0].StartsWith("\"closeRequested\"", StringComparison.Ordinal);
                foreach (var name in names)
                {
                    var root = $$"""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "{{name}}" } }""";
                    var tree = await AnalyzerRun.RunHub(BindingSamples.Hub(root, "[]"));
                    right &= tree.Ids.Contains("HUI024") != (name == "Children");
                }

                return right;
            },
            iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies that any file chooser, clipboard and view model settings of an interaction are written or reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInteractionSettings_AreWrittenOrReported()
    {
        var checkedCases = 0;
        var member = Gen.OneOf("Files", "Numbered", "Copied", "Asked", "Counted", "Parent.Counted", "Parent.Index", "Parent.Plain");
        var settings = Gen.OneOf("{}", "3", "true", "[]", "\"all\"", """{ "title": "Open" }""", """{ "title": 3 }""", """{ "other": 1 }""", """{ "filters": 3 }""");
        var other = Gen.OneOf("\"viewModel\": 3", "\"viewModel\": \"Sample.Choice\"", "\"viewModel\": \"Sample.Nowhere\"", "\"clipboard\": \"copy\"", "\"clipboard\": \"paste\"", "\"clipboard\": 3");
        await Gen.Select(member, settings, other, Gen.Bool).SampleAsync(
            async (bound, files, named, asksFiles) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var setting = asksFiles ? $"\"files\": {files}" : named;
                var interactions = $$"""[ { "bind": "{{bound}}", {{setting}} } ]""";
                var outcome = await AnalyzerRun.RunHub(BindingSamples.Hub("""{ "type": "Column" }""", interactions));
                return outcome.GeneratorProblems.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
