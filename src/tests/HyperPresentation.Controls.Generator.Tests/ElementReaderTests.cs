// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how elements are read from a layout: their type, name and children, and each way they can be refused.</summary>
public sealed class ElementReaderTests
{
    /// <summary>Verifies that an element that cannot be read is reported with the rule it breaks.</summary>
    /// <param name="root">The element.</param>
    /// <param name="id">The report's id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("5", "HUI005")]
    [Arguments("[]", "HUI005")]
    [Arguments("""{ "type": "Column", "children": [ 5 ] }""", "HUI005")]
    [Arguments("""{ "type": "Column", "children": 5 }""", "HUI005")]
    [Arguments("""{ "type": "Column", "children": {} }""", "HUI005")]
    [Arguments("{}", "HUI003")]
    [Arguments("""{ "text": "a", "type": 5 }""", "HUI003")]
    [Arguments("""{ "type": "" }""", "HUI003")]
    [Arguments("""{ "type": "Nothing" }""", "HUI003")]
    [Arguments("""{ "type": "System.String" }""", "HUI003")]
    [Arguments("""{ "type": "Column", "children": [ { "type": "Nothing", "children": [ 1 ] } ] }""", "HUI003")]
    [Arguments("""{ "type": "Sample.NeedsOrientation" }""", "HUI017")]
    [Arguments("""{ "type": "Sample.PrivateConstructor" }""", "HUI017")]
    [Arguments("""{ "type": "Label", "children": [] }""", "HUI013")]
    [Arguments("""{ "type": "Label", "name": 5 }""", "HUI007")]
    [Arguments("""{ "type": "Label", "name": "Bind" }""", "HUI007")]
    public async Task Element_IsReported(string root, string id)
    {
        var outcome = await WideModel.Run(root);

        await Assert.That(outcome.Ids).Contains(id);
    }

    /// <summary>Verifies that the type may come after other members, and a type named in full is found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Element_TypeMayComeLastAndBeNamedInFull()
    {
        var outcome = await WideModel.Run("""{ "children": [ { "text": "a", "type": "HyperPresentation.Controls.Elements.Label" } ], "type": "Column" }""");

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }
}
