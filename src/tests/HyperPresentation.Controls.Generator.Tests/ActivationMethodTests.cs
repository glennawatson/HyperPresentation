// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks which view model methods a list view may run with the row the user opens.</summary>
public sealed class ActivationMethodTests
{
    /// <summary>A view model with methods of each shape, only some of which take one row.</summary>
    private const string Source = """
        namespace Sample;

        public sealed class Row { }

        public class BaseHub { public void Inherited(Row row) { } }

        public sealed class Hub : BaseHub
        {
            public System.Collections.Generic.List<Row> Items { get; } = new();
            public void Take(Row row) { }
            public void Any(object row) { }
            public static void Still(Row row) { }
            internal void Inside(Row row) { }
            public void Generic<T>(T row) { }
            public void Two(Row row, Row other) { }
            public void Number(int value) { }
            public void ByRef(ref Row row) { }
        }
        """;

    /// <summary>Verifies that a public instance method that takes one row, declared here or in a base, is run with the row.</summary>
    /// <param name="name">The method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Take")]
    [Arguments("Any")]
    [Arguments("Inherited")]
    public async Task MethodTakingARow_IsRun(string name)
    {
        var outcome = await Run(name);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains($"viewModel.{name}(item)");
    }

    /// <summary>Verifies that any other method, and a name that matches nothing, is reported rather than run.</summary>
    /// <param name="name">The name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Still")]
    [Arguments("Inside")]
    [Arguments("Generic")]
    [Arguments("Two")]
    [Arguments("Number")]
    [Arguments("ByRef")]
    [Arguments("Nothing")]
    public async Task OtherMethod_IsReported(string name)
    {
        var outcome = await Run(name);

        await Assert.That(outcome.Ids).IsNotEmpty();
        await Assert.That(outcome.Generated).DoesNotContain("FollowActivation");
    }

    /// <summary>Runs the generator over a list view whose rows run a name.</summary>
    /// <param name="activated">The name.</param>
    /// <returns>The outcome.</returns>
    private static Task<GeneratorOutcome> Run(string activated)
    {
        var layout = $$"""
            { "class": "Sample.HubView", "viewModel": "Sample.Hub", "root": { "type": "ListView", "itemList": { "bind": "Items", "activated": "{{activated}}" } } }
            """;
        return GeneratorRun.Run(layout, Source);
    }
}
