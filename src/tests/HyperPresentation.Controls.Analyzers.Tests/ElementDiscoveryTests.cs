// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>
/// Checks that a layout learns what an element offers from the element's own type: a new control, a new public property and the
/// interfaces and names on them are all it needs, with no change to the generator.
/// </summary>
public sealed class ElementDiscoveryTests
{
    /// <summary>A view model and controls the generator has never been told about.</summary>
    private const string Source = """
        namespace Sample;

        public sealed record Stop(string Label, int At);

        public sealed class Trip
        {
            public string[] Names { get; } = [];
            public System.Collections.Generic.List<Stop> Stops { get; } = new();
        }

        public sealed partial class Chooser : HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.ITextRows
        {
            public System.Collections.Generic.IReadOnlyList<string> Items { get; set; } = [];
            public int SelectedIndex { get; set; }
            public System.IObservable<int> SelectedIndexChanged { get; } = null!;
            public uint Tint { get; set; }
            public int Count { get; set; }
            public System.Collections.Generic.IReadOnlyList<Stop> Route { get; set; } = [];
            internal string Inner { get; set; } = "";
            public HyperPresentation.Controls.Elements.KeyChord Shortcut { get; set; }
            private void Release() { }
        }

        public sealed partial class Opener : HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.IActivatableRows
        {
            public System.Collections.Generic.IReadOnlyList<string> Items { get; set; } = [];
            public int SelectedIndex { get; set; }
            public System.IObservable<int> SelectedIndexChanged { get; } = null!;
            public System.IObservable<int> Activated { get; } = null!;
            private void Release() { }
        }

        public sealed partial class Grove : HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.ITreeRows
        {
            public System.Collections.Generic.IReadOnlyList<HyperPresentation.Controls.Elements.TreeNode> Roots { get; set; } = [];
            public HyperPresentation.Controls.Elements.TreeNode? SelectedNode { get; set; }
            public System.IObservable<HyperPresentation.Controls.Elements.TreeNode> SelectedNodeChanged { get; } = null!;
            private void Release() { }
        }
        """;

    /// <summary>Verifies that a property no element has is reported with the members the element's type does have, sorted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownProperty_ListsTheMembersTheTypeOffers()
    {
        var outcome = await Run("""{ "type": "Sample.Chooser", "nothing": 1 }""");
        var message = outcome.Problems.Single().GetMessage(CultureInfo.InvariantCulture);

        await Assert.That(outcome.Ids).Contains(Diagnostics.UnknownProperty.Id);
        await Assert.That(message).Contains("it has: ");
        await Assert.That(message).Contains("count, ");
        await Assert.That(message).Contains(", route, ");
        await Assert.That(message).Contains("selectedIndexChanged");
        await Assert.That(message).DoesNotContain("inner");
    }

    /// <summary>Verifies that a property that is not public stays out of layouts and is unknown to them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IgnoredProperty_IsUnknown()
    {
        var outcome = await Run("""{ "type": "Sample.Chooser", "inner": "x" }""");

        await Assert.That(outcome.Ids).Contains(Diagnostics.UnknownProperty.Id);
    }

    /// <summary>Verifies that only an unsigned property takes a hex code as a colour, and a signed number takes a plain number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Color_IsOnlyForAnUnsignedProperty()
    {
        var colored = await Run("""{ "type": "Sample.Chooser", "tint": "#3D6FB6", "count": 7 }""");
        var counted = await Run("""{ "type": "Sample.Chooser", "count": "#3D6FB6" }""");

        await Assert.That(colored.Errors).IsEmpty();
        await Assert.That(colored.Generated).Contains("Tint = 0xFF3D6FB6u");
        await Assert.That(colored.Generated).Contains("Count = 7");
        await Assert.That(counted.Ids).Contains(Diagnostics.WrongValue.Id);
    }

    /// <summary>Verifies that a list of records and a key chord are written as literals, from the types' constructors and parser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Records_AndChords_AreWrittenFromTheirTypes()
    {
        var outcome = await Run("""{ "type": "Sample.Chooser", "route": [ { "label": "Home", "at": 3 } ], "shortcut": "Ctrl+Shift+S" }""");

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("new global::Sample.Stop(Label: \"Home\", At: 3)");
        await Assert.That(outcome.Generated).Contains("KeyChord.Parse(\"Ctrl+Shift+S\")");
    }

    /// <summary>Verifies that an element that shows rows of text takes an item list, and one that cannot be opened takes no activation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemList_IsOfferedToAnyElementThatShowsRows()
    {
        var chosen = await Run("""{ "type": "Sample.Chooser", "itemList": { "bind": "Names" } }""");
        var opened = await Run("""{ "type": "Sample.Opener", "itemList": { "bind": "Names", "activated": "Go" } }""");
        var refused = await Run("""{ "type": "Sample.Chooser", "itemList": { "bind": "Names", "activated": "Go" } }""");

        await Assert.That(chosen.Ids).IsEmpty();
        await Assert.That(chosen.Generated).Contains("ItemLists.Bind<string>");
        await Assert.That(opened.Ids).DoesNotContain(Diagnostics.UnknownProperty.Id);
        await Assert.That(refused.Ids).Contains(Diagnostics.UnknownMember.Id);
    }

    /// <summary>Verifies that an element that shows a tree takes an item tree, and one that does not is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemTree_IsOfferedToAnyElementThatShowsATree()
    {
        var grown = await Run("""{ "type": "Sample.Grove", "itemTree": { "bind": "Names" } }""");
        var refused = await Run("""{ "type": "Sample.Chooser", "itemTree": { "bind": "Names" } }""");

        await Assert.That(grown.Ids).IsEmpty();
        await Assert.That(grown.Generated).Contains("ItemTrees.Bind<string>");
        await Assert.That(refused.Ids).Contains(Diagnostics.UnknownProperty.Id);
    }

    /// <summary>Runs the generator over a root element bound to the trip.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The outcome.</returns>
    private static Task<AnalyzerOutcome> Run(string root) =>
        AnalyzerRun.Run($$"""{ "class": "Sample.TripView", "viewModel": "Sample.Trip", "root": {{root}} }""", Source);
}
