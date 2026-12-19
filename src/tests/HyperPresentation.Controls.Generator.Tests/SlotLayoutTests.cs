// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the members of a control that hold elements: one set to a property, and several added to a panel or collection.</summary>
public sealed class SlotLayoutTests
{
    /// <summary>A control with a place for a header, a body panel, a typed collection of pages, and members that take no elements.</summary>
    private const string Source = """
        #nullable enable
        using System.Collections.Generic;
        using System.Collections.ObjectModel;
        using HyperPresentation.Controls.Elements;

        namespace Sample;

        public sealed partial class Page : IGenerated, IPanel
        {
            public string Title { get; set; } = "";
        }

        public sealed partial class Wizard : IGenerated, IPanel, IComposedControl
        {
            public IElement? Header { get; set; }

            public Page? Summary { get; set; }

            public IPanel? Extras { get; set; }

            public Column Body { get; } = new();

            public Collection<Page> Pages { get; } = [];

            public ICollection<IElement> Notes { get; } = [];

            public Page[] Fixed { get; } = [];

            public List<string> Names { get; } = [];
        }

        public sealed class Trip
        {
            public IElement? Banner { get; set; }
        }
        """;

    /// <summary>Verifies elements go to the property, panel or collection the member names, each built with its own members.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Elements_GoWhereTheMemberSays()
    {
        var outcome = await Run(
            """
            { "type": "Sample.Wizard",
              "header": { "type": "Label", "text": "Trip", "name": "heading" },
              "summary": { "type": "Sample.Page", "title": "End" },
              "extras": { "type": "Sample.Page" },
              "body": [ { "type": "Button", "text": "One" }, { "type": "Button", "text": "Two" } ],
              "pages": [ { "type": "Sample.Page", "title": "First", "children": [ { "type": "Label", "text": "x" } ] }, { "type": "Sample.Page" } ],
              "notes": [ { "type": "Label" } ] }
            """);

        await Assert.That(outcome.Problems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("element0.Header = element1;");
        await Assert.That(outcome.Generated).Contains("element0.Summary = element2;");
        await Assert.That(outcome.Generated).Contains("element0.Extras = element3;");
        await Assert.That(outcome.Generated).Contains("element0.Body.Add(element4);");
        await Assert.That(outcome.Generated).Contains("element0.Body.Add(element5);");
        await Assert.That(outcome.Generated).Contains("element0.Pages.Add(element6);");
        await Assert.That(outcome.Generated).Contains("element6.Add(element7);");
        await Assert.That(outcome.Generated).Contains("element0.Pages.Add(element8);");
        await Assert.That(outcome.Generated).Contains("element0.Notes.Add(element9);");
        await Assert.That(outcome.Generated).Contains("Heading");
    }

    /// <summary>Verifies a property that holds an element can still be bound to one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ElementProperty_CanBeBound()
    {
        var outcome = await Run("""{ "type": "Sample.Wizard", "header": { "bind": "Banner", "mode": "oneTime" } }""");

        await Assert.That(outcome.Problems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(".Header = viewModel.Banner;");
    }

    /// <summary>Verifies what does not fit the place is reported there.</summary>
    /// <param name="members">The members of the control.</param>
    /// <param name="problem">A part of the report.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"pages\": [ { \"type\": \"Label\" } ]", "\"pages\" takes Sample.Page, not HyperPresentation.Controls.Elements.Label")]
    [Arguments("\"summary\": { \"type\": \"Label\" }", "\"summary\" takes Sample.Page")]
    [Arguments("\"extras\": { \"type\": \"Label\" }", "\"extras\" takes HyperPresentation.Controls.Elements.IPanel")]
    [Arguments("\"body\": { \"type\": \"Label\" }", "\"body\" is an array of elements")]
    [Arguments("\"body\": \"x\"", "\"body\" is an array of elements")]
    [Arguments("\"notes\": [ \"x\" ]", "An element is a JSON object")]
    [Arguments("\"fixed\": [ { \"type\": \"Sample.Page\" } ]", "fixed")]
    [Arguments("\"names\": [ { \"type\": \"Label\" } ]", "names")]
    [Arguments("\"missing\": 1", "body, ")]
    [Arguments("\"missing\": 1", "pages, ")]
    public async Task WhatDoesNotFit_IsReported(string members, string problem)
    {
        var outcome = await Run($$"""{ "type": "Sample.Wizard", {{members}} }""");

        await Assert.That(outcome.Problems.Length).IsEqualTo(1);
        await Assert.That(outcome.Problems[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)).Contains(problem);
    }

    /// <summary>Verifies the named panels of a control a layout declares take elements of their own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeclaredControl_TakesElementsInItsNamedPanels()
    {
        const string control = """
            { "class": "Sample.Card", "control": { "properties": { "caption": "string" }, "content": "body" },
              "root": { "type": "Column", "children": [
                { "type": "Label", "text": { "bind": "Caption" } }, { "type": "Column", "name": "body" }, { "type": "Row", "name": "actions" } ] } }
            """;
        const string view = """
            { "class": "Sample.View", "root": { "type": "Sample.Card", "caption": "Hi",
                "children": [ { "type": "Label", "text": "x" } ], "actions": [ { "type": "Button", "text": "Go" } ] } }
            """;
        var outcome = await GeneratorRun.RunFiles([new LayoutText("/project/Card.ui.json", control), new LayoutText("/project/View.ui.json", view)]);

        await Assert.That(outcome.Problems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("element0.Body.Add(element1);");
        await Assert.That(outcome.Generated).Contains("element0.Actions.Add(element2);");
    }

    /// <summary>Runs the generator over a root element bound to the trip.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The outcome.</returns>
    private static Task<GeneratorOutcome> Run(string root) =>
        GeneratorRun.Run($$"""{ "class": "Sample.TripView", "viewModel": "Sample.Trip", "root": {{root}} }""", Source);
}
