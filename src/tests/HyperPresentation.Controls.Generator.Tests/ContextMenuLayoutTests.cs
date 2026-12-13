// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a layout's "contextMenu": its items become a menu the element is given.</summary>
public sealed class ContextMenuLayoutTests
{
    /// <summary>Verifies the items are built into a menu set as the element's context menu, and a named, bound item is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_BecomeTheElementsMenu()
    {
        var outcome = await WideModel.Run("""
            {
              "type": "Column",
              "children": [
                {
                  "type": "Label",
                  "text": "Notes",
                  "contextMenu": [
                    { "type": "MenuItem", "name": "copy", "text": { "bind": "Typed" } },
                    { "type": "Separator" },
                    { "type": "MenuItem", "text": "Paste" }
                  ]
                }
              ]
            }
            """);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("var element2 = new global::HyperPresentation.Controls.Elements.Menu();");
        await Assert.That(outcome.Generated).Contains("element1.ContextMenu = element2;");
        await Assert.That(outcome.Generated).Contains("element2.Add(element3);");
        await Assert.That(outcome.Generated).Contains("element2.Add(element5);");
        await Assert.That(outcome.Generated).Contains("public global::HyperPresentation.Controls.Elements.MenuItem Copy");
    }

    /// <summary>Verifies a context menu that is not an array of items is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NotAnArray_IsReported()
    {
        var outcome = await WideModel.Run("""{ "type": "Label", "contextMenu": { "type": "MenuItem" } }""");

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI005"]);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
    }
}
