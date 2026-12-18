// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks which members of a view model a layout can read, and which of them it writes a chosen row back to.</summary>
public sealed class MemberReachTests
{
    /// <summary>A view model with a selected row held in each kind of member, and members a layout cannot reach.</summary>
    private const string Source = """
        namespace Sample;

        public sealed class Row { }

        public sealed class Hub
        {
            public System.Collections.Generic.List<Row> Items { get; } = new();
            public Row Settable { get; set; } = new();
            public Row Field = new();
            public Row GetOnly { get; } = new();
            public Row InitOnly { get; init; } = new();
            public readonly Row Frozen = new();
            public static Row SharedSettable { get; set; } = new();
            public static Row SharedGetOnly { get; } = new();
            public static Row SharedField = new();
            public Row this[int index] => new();
            private Row Secret { get; set; } = new();
            private Row secretField = new();
            private static Row SharedSecret { get; set; } = new();
            private static Row sharedSecretField = new();
            public static Row Make() => new();
        }
        """;

    /// <summary>Verifies a chosen row is written back only to an instance member with a setter the generated code can call.</summary>
    /// <param name="selected">The selected member.</param>
    /// <param name="written">Whether the choice is written back.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Settable", true)]
    [Arguments("Field", true)]
    [Arguments("GetOnly", false)]
    [Arguments("InitOnly", false)]
    [Arguments("Frozen", false)]
    [Arguments("SharedSettable", false)]
    [Arguments("SharedGetOnly", false)]
    [Arguments("SharedField", false)]
    public async Task Selection_IsWrittenBackOnlyWhereItCanBe(string selected, bool written)
    {
        var outcome = await Run($$"""{ "type": "ListView", "itemList": { "bind": "Items", "selected": "{{selected}}" } }""");

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated.Contains(".SelectedIndexChanged", StringComparison.Ordinal)).IsEqualTo(written);
    }

    /// <summary>Verifies a binding to a member the generated code cannot reach, or one that is no value, is reported.</summary>
    /// <param name="name">The member's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Item")]
    [Arguments("Secret")]
    [Arguments("secretField")]
    [Arguments("SharedSecret")]
    [Arguments("sharedSecretField")]
    [Arguments("Make")]
    [Arguments("Nothing")]
    public async Task UnreachableMember_IsReported(string name)
    {
        var outcome = await Run($$"""{ "type": "Label", "text": { "bind": "{{name}}" } }""");

        await Assert.That(outcome.Ids).IsNotEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Runs the generator over a root element bound to the model.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The outcome.</returns>
    private static Task<GeneratorOutcome> Run(string root) =>
        GeneratorRun.Run($$"""{ "class": "Sample.HubView", "viewModel": "Sample.Hub", "root": {{root}} }""", Source);
}
