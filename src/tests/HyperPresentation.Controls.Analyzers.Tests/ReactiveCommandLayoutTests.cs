// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks a layout that gives a ReactiveUI command a value of another type is refused, since the command throws when it is run with one.</summary>
public sealed class ReactiveCommandLayoutTests
{
    /// <summary>A view model with a command of each kind, and values to give them.</summary>
    private const string Model = """
        #nullable enable
        namespace Sample;

        using ReactiveUI;
        using ReactiveUI.Primitives;

        public class Animal { }
        public sealed class Cat : Animal { }
        public sealed class Row { public string Name { get; } = ""; public static implicit operator Ticket(Row row) => new(); }
        public sealed class Ticket { }

        public sealed class Model
        {
            public ReactiveCommand<RxVoid, int> Save { get; } = new();
            public ReactiveCommand<System.Reactive.Unit, int> Old { get; } = new();
            public ReactiveCommand<double, int> Zoom { get; } = new();
            public ReactiveCommand<double?, int> ZoomOrFit { get; } = new();
            public ReactiveCommand<int, int> Go { get; } = new();
            public ReactiveCommand<bool, int> Set { get; } = new();
            public ReactiveCommand<string, int> Find { get; } = new();
            public ReactiveCommand<string?, int> FindOrClear { get; } = new();
            public ReactiveCommand<Cat, int> Feed { get; } = new();
            public ReactiveCommand<object, int> Anything { get; } = new();
            public ReactiveCommand<Row, int> Open { get; } = new();
            public ReactiveCommand<Ticket, int> Print { get; } = new();
            public ReactiveUI.Reactive.IRunCommand<double> Other { get; } = null!;
            public System.Windows.Input.ICommand Plain { get; } = null!;
            public double Size { get; }
            public int Count { get; }
            public int? MaybeCount { get; }
            public string Name { get; } = "";
            public Animal Pet { get; } = new();
            public dynamic Loose { get; } = 1;
            public System.Collections.ObjectModel.ObservableCollection<Row> Rows { get; } = [];
        }
        """;

    /// <summary>The id of a value a command never takes.</summary>
    private const string Wrong = "HUI034";

    /// <summary>The id of a command given no value.</summary>
    private const string Missing = "HUI035";

    /// <summary>Verifies a command's bound parameter is checked against the type the command takes.</summary>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The path its parameter is bound to.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Zoom", "Size", "")]
    [Arguments("ZoomOrFit", "Size", "")]
    [Arguments("Zoom", "Count", Wrong)]
    [Arguments("Other", "Count", Wrong)]
    [Arguments("Zoom", "Name", Wrong)]
    [Arguments("Go", "MaybeCount", "")]
    [Arguments("Save", "Name", Wrong)]
    [Arguments("Feed", "Pet", "")]
    [Arguments("Feed", "Name", Wrong)]
    [Arguments("Anything", "Count", "")]
    [Arguments("Go", "Loose", "")]
    [Arguments("Plain", "Count", "")]
    public async Task BoundParameter_IsChecked(string command, string parameter, string expected)
    {
        var ids = await Ids($$"""{ "type": "Button", "clicked": { "command": "{{command}}", "parameter": { "bind": "{{parameter}}", "mode": "oneTime" } } }""");

        await Assert.That(ids).IsEqualTo(expected);
    }

    /// <summary>Verifies a command with no parameter written is checked against what the signal gives it.</summary>
    /// <param name="element">The element and its signal, before the command.</param>
    /// <param name="command">The command.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"type\": \"Button\", \"clicked\"", "Save", "")]
    [Arguments("\"type\": \"Button\", \"clicked\"", "Old", "")]
    [Arguments("\"type\": \"Button\", \"clicked\"", "Zoom", Missing)]
    [Arguments("\"type\": \"Button\", \"clicked\"", "ZoomOrFit", "")]
    [Arguments("\"type\": \"Button\", \"clicked\"", "Find", Missing)]
    [Arguments("\"type\": \"Button\", \"clicked\"", "FindOrClear", "")]
    [Arguments("\"type\": \"Slider\", \"valueChanged\"", "Zoom", "")]
    [Arguments("\"type\": \"Slider\", \"valueChanged\"", "Go", Missing)]
    [Arguments("\"type\": \"Slider\", \"valueChanged\"", "Save", "")]
    [Arguments("\"type\": \"ComboBox\", \"selectedIndexChanged\"", "Zoom", Wrong)]
    public async Task SignalValue_IsChecked(string element, string command, string expected)
    {
        var ids = await Ids($$"""{ {{element}}: { "command": "{{command}}" } }""");

        await Assert.That(ids).IsEqualTo(expected);
    }

    /// <summary>Verifies a written parameter is refused by a command that takes nothing, and kept as its own type by one that takes it.</summary>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Save", "1", Wrong)]
    [Arguments("Old", "\"x\"", Wrong)]
    [Arguments("Zoom", "2", "")]
    [Arguments("Set", "true", "")]
    public async Task WrittenParameter_IsChecked(string command, string parameter, string expected)
    {
        var ids = await Ids($$"""{ "type": "Button", "clicked": { "command": "{{command}}", "parameter": {{parameter}} } }""");

        await Assert.That(ids).IsEqualTo(expected);
    }

    /// <summary>Verifies the command a list runs for the row opened is checked against the type of the rows, and one that takes nothing is given nothing.</summary>
    /// <param name="command">The command.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <param name="givesNothing">Whether the command is run with nothing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Open", "", false)]
    [Arguments("Save", "", true)]
    [Arguments("Old", "", true)]
    [Arguments("Zoom", Wrong, false)]
    [Arguments("Plain", "", false)]
    public async Task OpenedRow_IsChecked(string command, string expected, bool givesNothing)
    {
        var root = $$"""{ "type": "ListView", "itemList": { "bind": "Rows", "text": "Name", "activated": "{{command}}" } }""";

        var ids = await Ids(root);
        var outcome = await Run(root);

        await Assert.That(ids).IsEqualTo(expected);
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated.Contains("static _ => null, ", StringComparison.Ordinal)).IsEqualTo(givesNothing);
    }

    /// <summary>
    /// Verifies a command is checked against the item a tab shows. One that takes a type the item converts to is refused, as nothing
    /// converts a value held as an object.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Open", "")]
    [Arguments("Print", Wrong)]
    public async Task ItemOfATab_IsChecked(string command, string expected)
    {
        const string RowView = """{ "class": "Sample.RowView", "viewModel": "Sample.Row", "root": { "type": "TabPage", "header": { "bind": "Name", "mode": "oneTime" } } }""";
        var tabs = GeneratorRun.Layout($$"""{ "type": "TabView", "itemViews": "Rows", "contextRequested": { "command": "{{command}}" } }""");

        var outcome = await AnalyzerRun.RunFiles([new LayoutText(GeneratorRun.LayoutPath, tabs), new LayoutText("/project/Views/Row.ui.json", RowView)], Model, ReactiveCommands.Source);

        await Assert.That(string.Join(',', outcome.Ids)).IsEqualTo(expected);
    }

    /// <summary>Verifies the message says what the command takes and what it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Message_NamesBothTypes()
    {
        var outcome = await Run("""{ "type": "Button", "clicked": { "command": "Zoom", "parameter": { "bind": "Count", "mode": "oneTime" } } }""");

        await Assert.That(outcome.Problems[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo("'Zoom' takes double, and is given int");
    }

    /// <summary>Runs the analyzer over a root element.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The outcome.</returns>
    private static Task<AnalyzerOutcome> Run(string root) => AnalyzerRun.Run(GeneratorRun.Layout(root), Model, ReactiveCommands.Source);

    /// <summary>Gets the ids reported for a root element.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The ids, but for the note that a value is read once, joined by commas.</returns>
    private static async Task<string> Ids(string root) => string.Join(',', (await Run(root)).Ids.Where(static id => id != Diagnostics.ReadOnce.Id));
}
