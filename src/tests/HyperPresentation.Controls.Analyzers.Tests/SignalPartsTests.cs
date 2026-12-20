// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks that a signal whose value names an element and some numbers reaches a view model that knows no controls.</summary>
public sealed class SignalPartsTests
{
    /// <summary>Verifies that the item the element shows, and the value's properties by name, are handed on.</summary>
    /// <param name="signal">The signal member of a tab view whose pages come from items.</param>
    /// <param name="code">What the generated code holds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"contextRequested\": \"Close\"", "ItemOf(value.Page)!)")]
    [Arguments("\"contextRequested\": { \"command\": \"CloseItem\" }", ".ItemOf(value.Page)!, ")]
    [Arguments("\"reorderRequested\": \"MoveItem\"", "viewModel.MoveItem(value.FromIndex, value.ToIndex)")]
    [Arguments("\"reorderRequested\": \"MoveTo\"", ".ItemOf(value.Page)!, value.ToIndex)")]
    public async Task Parts_AreHandedOn(string signal, string code)
    {
        var outcome = await AnalyzerRun.RunHub(BindingSamples.Hub($$"""{ "type": "TabView", "itemViews": "Items", {{signal}} }""", "[]"));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(code);
    }

    /// <summary>Verifies that a method with a parameter nothing in the value fits is reported, with and without item views.</summary>
    /// <param name="root">The element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "TabView", "itemViews": "Items", "reorderRequested": "Swap" }""")]
    [Arguments("""{ "type": "TabView", "reorderRequested": "Trade" }""")]
    [Arguments("""{ "type": "TabView", "itemViews": "Items", "selectedIndexChanged": "MoveTo" }""")]
    [Arguments("""{ "type": "TabView", "reorderRequested": "MoveTo" }""")]
    [Arguments("""{ "type": "TabView", "contextRequested": "Close" }""")]
    public async Task PartThatFitsNothing_IsReported(string root)
    {
        var outcome = await AnalyzerRun.RunHub(BindingSamples.Hub(root, "[]"));

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI012"]);
    }
}
