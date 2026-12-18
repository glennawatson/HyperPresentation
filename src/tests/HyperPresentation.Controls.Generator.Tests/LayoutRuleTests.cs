// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the problems reported for values a layout writes that an element cannot keep, and members written twice.</summary>
public sealed class LayoutRuleTests
{
    /// <summary>Verifies a value outside its property's limits is warned about, and the view is still built.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "ProgressBar", "value": 1.5 }""")]
    [Arguments("""{ "type": "ProgressBar", "value": -0.5 }""")]
    [Arguments("""{ "type": "Grid", "columns": 0 }""")]
    [Arguments("""{ "type": "Label", "width": -1 }""")]
    [Arguments("""{ "type": "Label", "grow": "Infinity", "width": "-Infinity" }""")]
    [Arguments("""{ "type": "ComboBox", "selectedIndex": -2 }""")]
    public async Task ValueOutsideLimits_IsWarnedAbout(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI029"]);
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("Build()");
    }

    /// <summary>Verifies values that contradict each other are warned about.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Slider", "minimum": 5, "maximum": 1 }""")]
    [Arguments("""{ "type": "Slider", "minimum": 5, "value": 1 }""")]
    [Arguments("""{ "type": "Slider", "value": 9, "maximum": 1 }""")]
    [Arguments("""{ "type": "RangeSlider", "lower": 9, "upper": 1 }""")]
    [Arguments("""{ "type": "Pager", "page": 4, "pageCount": 3 }""")]
    [Arguments("""{ "type": "ComboBox", "items": [ "a", "b" ], "selectedIndex": 2 }""")]
    [Arguments("""{ "type": "ListView", "items": [], "selectedIndex": 0 }""")]
    [Arguments("""{ "type": "RadioGroup", "selectedIndex": 1, "children": [ { "type": "RadioButton" } ] }""")]
    public async Task ContradictoryValues_AreWarnedAbout(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI031"]);
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies values inside their limits and in step with each other are accepted.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "ProgressBar", "value": 1 }""")]
    [Arguments("""{ "type": "Label", "width": "NaN", "height": 0 }""")]
    [Arguments("""{ "type": "Slider", "minimum": 1, "value": 1, "maximum": 1 }""")]
    [Arguments("""{ "type": "RangeSlider", "lower": 1, "upper": 9 }""")]
    [Arguments("""{ "type": "Pager", "page": 3, "pageCount": 3 }""")]
    [Arguments("""{ "type": "ComboBox", "items": [ "a", "b" ], "selectedIndex": 1 }""")]
    [Arguments("""{ "type": "ComboBox", "selectedIndex": 7 }""")]
    [Arguments("""{ "type": "ComboBox", "items": [ "a" ], "selectedIndex": -1 }""")]
    [Arguments("""{ "type": "RadioGroup", "selectedIndex": 0, "children": [ { "type": "RadioButton" } ] }""")]
    [Arguments("""{ "type": "Slider", "maximum": { "bind": "Size", "mode": "oneTime" }, "value": 500 }""")]
    public async Task ConsistentValues_AreAccepted(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies a member written twice, at any level of a layout, is an error.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Label", "text": "a", "text": "b" }""")]
    [Arguments("""{ "type": "Label", "type": "Button" }""")]
    [Arguments("""{ "type": "Label", "name": "a", "name": "b" }""")]
    [Arguments("""{ "type": "Column", "children": [], "children": [] }""")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Title", "bind": "Title" } }""")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Save", "command": "Save" } }""")]
    public async Task MemberWrittenTwice_IsReported(string root)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains("HUI030");
    }

    /// <summary>Verifies a layout's own member written twice is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutMemberWrittenTwice_IsReported()
    {
        var outcome = await GeneratorRun.Run(
            """{ "class": "Sample.View", "root": { "type": "Label" }, "root": { "type": "Button" } }""",
            GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI030"]);
    }

    /// <summary>Verifies binding members that would be left out, or are no flag, are reported.</summary>
    /// <param name="root">The element.</param>
    /// <param name="id">The rule.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Save", "bind": "Save" } }""", "HUI031")]
    [Arguments("""{ "type": "Button", "clicked": { "bind": "Save", "parameter": 1 } }""", "HUI031")]
    [Arguments("""{ "type": "Label", "isEnabled": { "bind": "Ready", "invert": "yes" } }""", "HUI005")]
    public async Task IgnoredBindingMembers_AreReported(string root, string id)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(root), GeneratorRun.Model);

        await Assert.That(outcome.Ids).Contains(id);
    }
}
