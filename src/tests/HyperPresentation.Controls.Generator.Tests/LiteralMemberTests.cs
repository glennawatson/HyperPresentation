// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the literal values a layout writes into element properties: objects, nulls, unbounded numbers and bytes.</summary>
public sealed class LiteralMemberTests
{
    /// <summary>A view model with a menu a layout binds to an element's context menu.</summary>
    private const string Menus = """
        namespace Sample;

        public sealed class Menus
        {
            public System.IObservable<HyperPresentation.Controls.Elements.Menu> Menu { get; } = null!;
        }
        """;

    /// <summary>Verifies an object written for a property whose type it can make is that value, not a binding.</summary>
    /// <param name="root">The element.</param>
    /// <param name="expected">The C# the value becomes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Chart", "plot": { "x": 1, "y": 2 } }""", "new global::HyperPresentation.Core.Layout.LayoutRect(")]
    [Arguments("{ \"type\": \"Chart\", \"plot\": /* place */ { // left edge\n \"x\": 1 } }", "new global::HyperPresentation.Core.Layout.LayoutRect(")]
    [Arguments("""{ "type": "ShortcutField", "shortcut": { "key": "other", "modifiers": "control" } }""", "new global::HyperPresentation.Controls.Elements.KeyChord(")]
    [Arguments("""{ "type": "ImageView", "image": { "width": 1, "height": 1, "bgra": [ 0, 0, 0, 255 ] } }""", "Bgra: new byte[] { 0, 0, 0, 255, }")]
    public async Task Object_IsTheValue(string root, string expected)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(expected);
    }

    /// <summary>Verifies null is written where the property takes it, and NaN and the infinities are written as text.</summary>
    /// <param name="root">The element.</param>
    /// <param name="expected">The C# the value becomes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Dialog", "dialogResult": null }""", "DialogResult = null")]
    [Arguments("""{ "type": "Avatar", "image": null }""", "Image = null")]
    [Arguments("""{ "type": "Label", "width": "NaN" }""", "Width = double.NaN")]
    [Arguments("""{ "type": "Label", "width": "Infinity" }""", "Width = double.PositiveInfinity")]
    [Arguments("""{ "type": "Chart", "minimum": "-Infinity" }""", "Minimum = double.NegativeInfinity")]
    [Arguments("""{ "type": "SheetView", "fallbackScale": "NaN" }""", "FallbackScale = float.NaN")]
    public Task ValuesJsonHasNoNumberFor_AreWritten(string root, string expected) => Object_IsTheValue(root, expected);

    /// <summary>Verifies null, or text that names no number, is refused where the property cannot take it.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Label", "text": null }""")]
    [Arguments("""{ "type": "Label", "isEnabled": null }""")]
    [Arguments("""{ "type": "Label", "width": "wide" }""")]
    [Arguments("""{ "type": "ImageView", "image": { "width": 1, "height": 1, "bgra": [ 256 ] } }""")]
    public async Task ValuesThePropertyCannotTake_AreRefused(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains("HUI005");
    }

    /// <summary>Verifies a panel's values are set once it has its children, so a value that names a child finds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PanelValues_AreSetAfterItsChildren()
    {
        const string Root = """{ "type": "RadioGroup", "name": "group", "selectedIndex": 1, "children": [ { "type": "RadioButton" }, { "type": "RadioButton" } ] }""";

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(Root), GeneratorRun.Model);
        var generated = outcome.Generated;
        var assigned = generated.IndexOf("element0.SelectedIndex = 1;", StringComparison.Ordinal);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(generated).Contains("RadioGroup { Name = \"group\" };");
        await Assert.That(assigned).IsGreaterThan(generated.IndexOf("element0.Add(element2);", StringComparison.Ordinal));
    }

    /// <summary>Verifies a context menu can be bound to a view model member.</summary>
    /// <param name="binding">The binding written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "bind": "Menu" }""")]
    [Arguments("""{ "mode": "oneWay", "bind": "Menu" }""")]
    public async Task ContextMenu_CanBeBound(string binding)
    {
        var outcome = await GeneratorRun.Run($$"""{ "class": "Sample.View", "viewModel": "Sample.Menus", "root": { "type": "Label", "contextMenu": {{binding}} } }""", Menus);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(".ContextMenu = value");
    }
}
