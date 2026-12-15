// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Fuzzes the element types a layout names, and what a list runs when a row is opened.</summary>
public sealed class ElementTypeFuzzTests
{
    /// <summary>A name the view model and rows have no member by.</summary>
    private const string NoMember = "Missing";

    /// <summary>The longest generated activation text.</summary>
    private const int LongestText = 8;

    /// <summary>The view model and rows.</summary>
    private const string Model = """
        namespace Sample;

        public sealed class Row { public string Title { get; set; } = ""; }

        public sealed class Model
        {
            public System.Collections.Generic.List<Row> Items { get; } = new();
            public string Title { get; set; } = "";
            public Row? Chosen { get; set; }
            public Row Fixed { get; } = new();
            public void Take(Row row) { }
        }
        """;

    /// <summary>Gets the elements that show rows, with the member that names them.</summary>
    private static string[] Lists { get; } = ["\"ListView\", \"itemList\"", "\"ComboBox\", \"itemList\"", "\"TabView\", \"itemViews\"", "\"Column\", \"itemViews\""];

    /// <summary>Gets the constructors an element class can declare; <c>{0}</c> is the class's name.</summary>
    private static string[] Constructors { get; } =
    [
        string.Empty,
        "public {0}() {{ }}",
        "internal {0}() {{ }}",
        "private {0}() {{ }}",
        "public {0}(int unused) {{ }}",
        "public {0}(int unused) {{ }} public {0}(string unused) {{ }}",
        "public {0}(int unused) {{ }} private {0}() {{ }}",
    ];

    /// <summary>Verifies that any selection over any element that shows rows is followed or reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySelection_IsFollowedOrReported()
    {
        var checkedCases = 0;
        var selected = Gen.OneOf("\"Chosen\"", "\"Fixed\"", "\"Title\"", "\"Missing\"", "\"Chosen.Title\"", "\"a..b\"", "3");
        await Gen.Select(Gen.Int[0, Lists.Length - 1], selected).SampleAsync(
            async (list, member) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var type = Lists[list].Split(", ");
                var layout = $$"""
                    { "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": {{type[0]}}, {{type[1]}}: { "bind": "Items", "selected": {{member}} } } }
                    """;
                const string RowLayout = """{ "class": "Sample.RowView", "viewModel": "Sample.Row", "root": { "type": "Column" } }""";
                var outcome = await GeneratorRun.RunFiles(
                    [new LayoutText("/project/Views/View.ui.json", layout), new LayoutText("/project/Views/Row.ui.json", RowLayout)],
                    Model);
                return outcome.GeneratorProblems.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any element class, however it is made, is created or reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyElementConstructor_IsMadeOrReported()
    {
        var checkedCases = 0;
        var name = Gen.String[Gen.Char.AlphaNumeric, 0, LongestText].Select(static text => $"Gadget{text}");
        await Gen.Select(name, Gen.Int[0, Constructors.Length - 1], Gen.Bool).SampleAsync(
            async (type, constructor, isAbstract) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var declared = string.Format(System.Globalization.CultureInfo.InvariantCulture, Constructors[constructor], type);
                var source = $$"""
                    namespace Sample
                    {
                        [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
                        public {{(isAbstract ? "abstract" : "sealed")}} partial class {{type}} { {{declared}} }
                    }
                    """;
                var layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "Sample.{{type}}" } }""";
                var outcome = await GeneratorRun.Run(layout, Model, source);

                // No constructor, or one without parameters the view can call, makes the element unless the class is abstract.
                return outcome.GeneratorProblems.IsEmpty && outcome.Ids.Count == 0 == (constructor <= 1 + 1 && !isAbstract);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any text for what a list runs when a row is opened is followed or reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyActivation_IsFollowedOrReported()
    {
        var checkedCases = 0;
        var activated = Gen.OneOf(
            Gen.OneOf("Take", "Title", NoMember, "Title.Length", "Items.Missing"),
            Gen.String[Gen.Char["Tak.e 1_-("], 0, LongestText]);
        var shown = Gen.OneOf("Title", NoMember);
        await Gen.Select(activated, shown.Null()).SampleAsync(
            async (text, label) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var shows = label is null ? string.Empty : $"\"text\": \"{label}\", ";
                var layout = $$"""
                    { "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "ListView", "itemList": { "bind": "Items", {{shows}}"activated": "{{text}}" } } }
                    """;
                var outcome = await GeneratorRun.Run(layout, Model);
                return outcome.GeneratorProblems.IsEmpty && outcome.Ids.Count == 0 == (text == "Take" && label != NoMember);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
