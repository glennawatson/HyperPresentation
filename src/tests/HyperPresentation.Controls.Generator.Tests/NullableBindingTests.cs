// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the code written for a view model whose values may be null compiles with no nullable warning, since an app may treat
/// every one as an error.
/// </summary>
public sealed class NullableBindingTests
{
    /// <summary>A view model whose values may be null, at the top and inside their types.</summary>
    private const string Models = """
        namespace Sample;

        public class Entry : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public string? Name { get; set; }
            public Entry[]? Children { get; }
            public Entry? Self => PropertyChanged is null ? null : this;
        }

        public sealed class Ask<TIn, TOut>
        {
            public System.IDisposable RegisterHandler<T>(System.Func<AskContext<TIn, TOut>, System.IObservable<T>> handler) => null!;
        }

        public sealed class AskContext<TIn, TOut>
        {
            public TIn Input { get; } = default!;
            public void SetOutput(TOut output) { }
        }

        public sealed class Picked
        {
            public Picked(Entry entry) => Result = entry.Name;
            public string? Result { get; }
        }

        public sealed class Box<T>
        {
            public T? Value { get; }
            public Ask<Entry, string?> PickName { get; } = new();
        }

        public static class Answers
        {
            public static string? Find(string? text) => text;
            public static void Seen(object? value) { }
            public static string[]? All(string? text) => text is null ? null : [text];
        }

        public sealed class Hub : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public string? Error { get; set; }
            public string? Title => PropertyChanged is null ? null : "";
            public Box<string?>? SelectedTab { get; set; }
            public Box<string?> Tab { get; } = new();
            public System.Collections.ObjectModel.ObservableCollection<Entry> Entries { get; } = [];
            public System.Collections.Generic.List<Entry>? Maybe { get; set; }
            public Entry? Current { get; set; }
            public System.Windows.Input.ICommand? Go { get; }
            public Ask<string?, bool> Copied { get; } = new();
            public Ask<string?, string?> Pasted { get; } = new();
            public Ask<object?, string[]?> Files { get; } = new();
            public Ask<string?, string?> Saved { get; } = new();
            public Ask<string?, string?> Found { get; } = new();
            public Ask<Entry, string?> Named { get; } = new();
            public Ask<Entry, bool> Shown { get; } = new();
            public Ask<string?, string> Strict { get; } = new();
            public Ask<string?, string[]> Listed { get; } = new();
            public Ask<Entry?, Entry> Echoed { get; } = new();
            public Ask<Entry?, bool> Maybes { get; } = new();
            public Ask<Entry?, bool> Wrapped { get; } = new();
            public Entry Chosen { get; set; } = new();
            public System.Collections.ObjectModel.ObservableCollection<string?> Words { get; } = [];
            public string? Word { get; set; }
            public void Heard(string? text) => PropertyChanged?.Invoke(this, new(nameof(Word)));
            public void Close(Entry entry) => PropertyChanged?.Invoke(this, new(nameof(Current)));
        }

        public sealed class Once
        {
            public string? Error { get; set; }
        }
        """;

    /// <summary>The layout of one entry, shown as a dialog and as an item.</summary>
    private const string EntryLayout =
        """{ "class": "Sample.EntryView", "viewModel": "Sample.Entry", "root": { "type": "Dialog", "children": [ { "type": "Label", "text": { "bind": "Name" } } ] } }""";

    /// <summary>The layout of a picked entry.</summary>
    private const string PickedLayout = """{ "class": "Sample.PickedView", "viewModel": "Sample.Picked", "root": { "type": "Dialog" } }""";

    /// <summary>Verifies each way a value that may be null reaches the view compiles without a nullable warning.</summary>
    /// <param name="root">The hub layout's root element.</param>
    /// <param name="interactions">Its interactions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "InfoBar", "message": { "bind": "Error" } }""", "[]")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Title" } }""", "[]")]
    [Arguments("""{ "type": "TextBox", "text": { "bind": "Error", "mode": "twoWay" } }""", "[]")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Current.Name" } }""", "[]")]
    [Arguments("""{ "type": "Label", "text": { "bind": "SelectedTab.Value" } }""", "[]")]
    [Arguments("""{ "type": "TextBox", "text": { "bind": "Current.Name", "mode": "twoWay" } }""", "[]")]
    [Arguments("""{ "type": "Button", "text": "Go", "clicked": { "command": "Go" } }""", "[]")]
    [Arguments("""{ "type": "Column", "contentView": "Current" }""", "[]")]
    [Arguments("""{ "type": "Column", "itemViews": "Maybe" }""", "[]")]
    [Arguments("""{ "type": "TabView", "itemViews": { "bind": "Entries", "selected": "Current" } }""", "[]")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Maybe", "text": "Name", "selected": "Current", "activated": "Close" } }""", "[]")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Entries", "text": "Name", "children": "Children", "selected": "Current" } }""", "[]")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "SelectedTab.PickName", "viewModel": "Sample.Picked" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Tab.PickName", "viewModel": "Sample.Picked" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Copied", "clipboard": "copy" }, { "bind": "Pasted", "clipboard": "paste" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Files", "files": { "multiple": true } }, { "bind": "Saved", "files": { "save": true } } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Found", "method": "Sample.Answers.Find" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Named", "view": "Sample.EntryView" }, { "bind": "Shown", "view": "Sample.EntryView" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Strict", "method": "Sample.Answers.Find" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Echoed", "view": "Sample.EntryView" } ]""")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Maybes", "view": "Sample.EntryView" }, { "bind": "Wrapped", "viewModel": "Sample.Picked" } ]""")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Entries", "text": "Name", "selected": "Chosen" } }""", "[]")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Entries", "text": "Name", "selected": "Chosen" } }""", "[]")]
    [Arguments("""{ "type": "TabView", "itemViews": { "bind": "Entries", "selected": "Chosen" } }""", "[]")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Words", "selected": "Word" } }""", "[]")]
    [Arguments("""{ "type": "TextBox", "textChanged": { "bind": "Word" } }""", "[]")]
    [Arguments("""{ "type": "TextBox", "textChanged": { "command": "Go", "parameter": { "bind": "Word" } } }""", "[]")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Listed", "method": "Sample.Answers.All" } ]""")]
    public async Task NullableValues_CompileWithoutWarnings(string root, string interactions)
    {
        var hub = $$"""{ "class": "Sample.HubView", "viewModel": "Sample.Hub", "interactions": {{interactions}}, "root": {{root}} }""";

        await Check(hub);
    }

    /// <summary>Verifies a member read once that may be null compiles without a nullable warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task ValueReadOnce_CompilesWithoutWarnings() =>
        Check("""{ "class": "Sample.HubView", "viewModel": "Sample.Once", "root": { "type": "InfoBar", "message": { "bind": "Error", "mode": "oneTime" } } }""");

    /// <summary>Builds the hub layout beside the others and checks what is written has no nullable warning.</summary>
    /// <param name="hub">The hub layout.</param>
    /// <returns>A task representing the check.</returns>
    private static async Task Check(string hub)
    {
        var outcome = await GeneratorRun.RunFiles(
            [
                new LayoutText("/project/Views/Hub.ui.json", hub),
                new LayoutText("/project/Views/Entry.ui.json", EntryLayout),
                new LayoutText("/project/Views/Picked.ui.json", PickedLayout),
            ],
            Models);
        var warnings = outcome.Compilation.GetDiagnostics()
            .Where(static problem => problem.Severity == DiagnosticSeverity.Error || problem.Id.StartsWith("CS86", StringComparison.Ordinal))
            .Select(static problem => $"{problem.Id} {problem.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} :: {Line(problem)}");

        await Assert.That(string.Join('\n', warnings)).IsEmpty();
    }

    /// <summary>Gets the line of code a problem is on.</summary>
    /// <param name="problem">The problem.</param>
    /// <returns>The line.</returns>
    private static string Line(Diagnostic problem) =>
        problem.Location.SourceTree?.GetText().Lines[problem.Location.GetLineSpan().StartLinePosition.Line].ToString().Trim() ?? string.Empty;
}
