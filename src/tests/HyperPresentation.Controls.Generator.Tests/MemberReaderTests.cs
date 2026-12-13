// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how an element's property is found for a layout member: only public instance properties count, and attributes on them are read for two-way bindings.</summary>
public sealed class MemberReaderTests
{
    /// <summary>Verifies that a property that is static, internal or an indexer is not found.</summary>
    /// <param name="member">The layout member's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("shared")]
    [Arguments("hidden")]
    [Arguments("item")]
    public async Task Property_ThatIsNotPublicInstanceIsNotFound(string member)
    {
        var outcome = await WideModel.Run($$"""{ "type": "Sample.Sticky", "{{member}}": "x" }""");

        await Assert.That(outcome.Ids).Contains(Diagnostics.UnknownProperty.Id);
    }

    /// <summary>Verifies that a two-way binding on a property whose attribute does not name a usable signal is refused.</summary>
    /// <param name="member">The property.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("tagged")]
    [Arguments("gone")]
    [Arguments("odd")]
    public async Task TwoWay_WithoutAUsableSignalIsRefused(string member)
    {
        var outcome = await WideModel.Run($$"""{ "type": "Sample.Sticky", "{{member}}": { "bind": "FromBase", "mode": "twoWay" } }""");

        await Assert.That(outcome.Ids).Contains(Diagnostics.NotTwoWay.Id);
    }

    /// <summary>Verifies that an attribute that names a signal on the element makes a two-way binding to a settable member.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwoWay_WithAUsableSignalIsWritten()
    {
        var outcome = await WideModel.Run("""{ "type": "Sample.Sticky", "note": { "bind": "FromBase", "mode": "twoWay" } }""");

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains("viewModel.FromBase = value");
    }
}
