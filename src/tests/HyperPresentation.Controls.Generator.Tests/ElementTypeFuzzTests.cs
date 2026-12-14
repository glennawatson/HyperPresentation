// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Fuzzes the element types a layout names, and what a list runs when a row is opened.</summary>
public sealed class ElementTypeFuzzTests
{
    /// <summary>The longest generated activation text.</summary>
    private const int LongestText = 8;

    /// <summary>The view model and rows.</summary>
    private const string Model = """
        namespace Sample;

        public sealed class Row { }

        public sealed class Model
        {
            public System.Collections.Generic.List<Row> Items { get; } = new();
            public string Title { get; set; } = "";
            public void Take(Row row) { }
        }
        """;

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

    /// <summary>Verifies that any element class, however it is made, is created or reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyElementConstructor_IsMadeOrReported()
    {
        var checkedCases = 0;
        var name = Gen.String[Gen.Char.AlphaNumeric, 0, LongestText].Select(static text => $"Gadget{text}");
        await Gen.Select(name, Gen.Int[0, Constructors.Length - 1]).SampleAsync(
            async (type, constructor) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var declared = string.Format(System.Globalization.CultureInfo.InvariantCulture, Constructors[constructor], type);
                var source = $$"""
                    namespace Sample
                    {
                        [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
                        public sealed partial class {{type}} { {{declared}} }
                    }
                    """;
                var layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "Sample.{{type}}" } }""";
                var outcome = await GeneratorRun.Run(layout, Model, source);

                // No constructor, or one without parameters the view can call, makes the element.
                return outcome.GeneratorProblems.IsEmpty && outcome.Ids.Count == 0 == (constructor <= 1 + 1);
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
            Gen.OneOf("Take", "Title", "Missing", "Title.Length", "Items.Missing"),
            Gen.String[Gen.Char["Tak.e 1_-("], 0, LongestText]);
        await activated.SampleAsync(
            async text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var layout = $$"""
                    { "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "ListView", "itemList": { "bind": "Items", "activated": "{{text}}" } } }
                    """;
                var outcome = await GeneratorRun.Run(layout, Model);
                return outcome.GeneratorProblems.IsEmpty && outcome.Ids.Count == 0 == (text == "Take");
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
