// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that each mistake in a layout is reported by its rule, and that a sound layout compiles with none.</summary>
public sealed class LayoutDiagnosticsTests
{
    /// <summary>Verifies that a sound layout with every kind of binding reports nothing and compiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SoundLayout_CompilesWithoutProblems()
    {
        const string root = """
            {
              "type": "Column",
              "children": [
                { "type": "Label", "kind": "heading", "text": { "bind": "Title", "mode": "oneTime" } },
                { "type": "CheckBox", "name": "dark", "isChecked": { "bind": "Dark", "mode": "twoWay" } },
                { "type": "Slider", "value": { "bind": "Size", "mode": "twoWay" }, "maximum": 10 },
                { "type": "ComboBox", "items": [ "a", "b" ] },
                { "type": "Button", "name": "save", "clicked": "Save", "isEnabled": { "bind": "Ready", "invert": true } }
              ]
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("public global::HyperPresentation.Controls.Elements.Button Save");
    }

    /// <summary>Verifies that a dialog's result can follow a view model's answer, a yes or no signal, with no problems.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogResult_FollowsAnAnswerSignal()
    {
        const string root = """{ "type": "Dialog", "title": "Asked", "dialogResult": { "bind": "Ready" }, "children": [ { "type": "Label", "text": "Sure?" } ] }""";

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("DialogResult");
    }

    /// <summary>Verifies that a mistake in an element is reported by its rule and stops the class being written.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Buton" }""", "HUI003")]
    [Arguments("""{ "type": "IElement" }""", "HUI017")]
    [Arguments("""{ "type": "Button", "colour": "red" }""", "HUI004")]
    [Arguments("""{ "type": "Button", "isDefault": "yes" }""", "HUI005")]
    [Arguments("""{ "type": "Column", "children": [ { "type": "Label", "name": "a" }, { "type": "Label", "name": "a" } ] }""", "HUI006")]
    [Arguments("""{ "type": "Label", "name": "content" }""", "HUI007")]
    [Arguments("""{ "type": "Label", "name": "two words" }""", "HUI007")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Title", "mode": "oneTime" } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Title", "invert": true, "mode": "oneTime" } }""", "HUI010")]
    [Arguments("""{ "type": "CheckBox", "isChecked": { "bind": "Ready", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Button", "isEnabled": { "bind": "Ready", "mode": "twoWay" } }""", "HUI011")]
    [Arguments("""{ "type": "Button", "clicked": "Count" }""", "HUI012")]
    [Arguments("""{ "type": "Button", "clicked": "Nowhere" }""", "HUI009")]
    [Arguments("""{ "type": "Button", "children": [] }""", "HUI013")]
    [Arguments("""{ "type": "Label", "kind": "loud" }""", "HUI016")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Title", "mode": "sideways" } }""", "HUI005")]
    public async Task ElementMistake_IsReported(string root, string rule)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains(rule);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Compilation.SyntaxTrees.Count()).IsEqualTo(1);
    }

    /// <summary>Verifies that a mistake in the layout around the elements is reported by its rule.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Sample.View", "root": """, "HUI001")]
    [Arguments("[ 1 ]", "HUI001")]
    [Arguments("""{ "class": "Sample.9View", "root": { "type": "Label" } }""", "HUI002")]
    [Arguments("""{ "root": { "type": "Label" } }""", "HUI002")]
    [Arguments("""{ "class": "Sample.View", "viewModel": "Sample.Nobody", "root": { "type": "Label" } }""", "HUI008")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Label", "text": { "bind": "Title" } } }""", "HUI014")]
    [Arguments("""{ "class": "Sample.View" }""", "HUI018")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Label" }, "theme": "dark" }""", "HUI021")]
    public async Task LayoutMistake_IsReported(string layout, string rule)
    {
        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that a plain member bound one way warns that it is read once, and still writes the class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainMember_WarnsItIsReadOnce()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Label", "text": { "bind": "Title" } }"""), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI015"]);
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("Text = viewModel.Title;");
    }

    /// <summary>Verifies that a problem is reported on the line and column of the JSON it is about.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Problem_IsReportedWhereItIs()
    {
        const string layout = """
            {
              "class": "Sample.View",
              "root": {
                "type": "Column",
                "children": [
                  { "type": "Buton" }
                ]
              }
            }
            """;
        const int line = 5;
        const int column = 16;

        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);
        var span = outcome.Problems.Single().Location.GetLineSpan();

        await Assert.That(span.Path).IsEqualTo(GeneratorRun.LayoutPath);
        await Assert.That(span.StartLinePosition.Line).IsEqualTo(line);
        await Assert.That(span.StartLinePosition.Character).IsEqualTo(column);
    }

    /// <summary>Verifies that comments in a layout are allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Comments_AreAllowed()
    {
        const string layout = """
            // The view.
            { "class": "Sample.View", /* no model */ "root": { "type": "Label", "text": "Hi" } }
            """;

        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>
    /// Verifies that a member the stream reaches after one that needs it is reported: the class, view model and translation come
    /// before the root, and the view model before the members that bind to it.
    /// </summary>
    /// <param name="layout">The layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "root": { "type": "Column" }, "class": "Sample.View" }""")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Column" }, "viewModel": "Sample.Model" }""")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Column" }, "translate": "Sample.Model.Missing" }""")]
    [Arguments("""{ "class": "Sample.View", "title": { "bind": "Title" }, "viewModel": "Sample.Model", "root": { "type": "Column" } }""")]
    [Arguments("""{ "interactions": [], "class": "Sample.View", "viewModel": "Sample.Model", "root": { "type": "Column" } }""")]
    [Arguments("""{ "class": "Sample.View", "root": { "type": "Column" }, "class": "Sample.Other" }""")]
    public async Task MemberOutOfOrder_IsReported(string layout)
    {
        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains("HUI028");
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that the window members of a layout whose class cannot be read are passed over, with only the class reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowMembers_OfABadClass_ArePassedOver()
    {
        const string layout = """{ "class": "Not a class", "viewModel": "Sample.Model", "title": { "bind": "Title" }, "root": { "type": "Column" } }""";

        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI002"]);
    }

    /// <summary>Verifies that a layout in order streams in one pass, each element whole before the next, the view model before the class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MembersInOrder_AreRead()
    {
        const string layout = """
            {
              "viewModel": "Sample.Model",
              "class": "Sample.View",
              "root": {
                "type": "Column",
                "name": "body",
                "children": [
                  { "type": "Label", "text": { "bind": "Title", "mode": "oneTime" } },
                  { "type": "Button", "clicked": "Save", "name": "save" }
                ]
              }
            }
            """;

        var outcome = await GeneratorRun.Run(layout, GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("public global::HyperPresentation.Controls.Elements.Column Body");
        await Assert.That(outcome.Generated).Contains("public global::HyperPresentation.Controls.Elements.Button Save");
    }

    /// <summary>Verifies that the hooks a hand-written half implements are declared with its modifier and called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hooks_FollowTheHandWrittenHalf()
    {
        const string half = """
            namespace Sample;

            public partial class View
            {
                internal int Built;

                private partial void OnBuilt(HyperPresentation.Controls.Elements.Label content) => Built++;
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "Label" }"""), GeneratorRun.Model, half);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("private partial void OnBuilt(");
        await Assert.That(outcome.Generated).DoesNotContain("OnBound");
    }
}
