// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks the controls a layout declares: what is written for them, how other layouts use them, and what is refused.</summary>
public sealed class ControlLayoutTests
{
    /// <summary>The number of damaged declarations read.</summary>
    private const int FuzzIterations = 2000;

    /// <summary>The path of the control's layout.</summary>
    private const string ControlPath = "/project/Controls/SearchBox.ui.json";

    /// <summary>The path of the screen's layout.</summary>
    private const string ScreenPath = "/project/Views/Screen.ui.json";

    /// <summary>A control that holds the second one.</summary>
    private const string First = """{ "class": "Acme.First", "control": {}, "root": { "type": "Column", "children": [ { "type": "Acme.Second" } ] } }""";

    /// <summary>A search box: each kind of member a control declares, and a part that takes children.</summary>
    private const string SearchBox = """
        {
          "class": "Acme.SearchBox",
          "control": {
            "properties": {
              "caption": { "type": "string", "required": true, "localizable": true },
              "text": "string",
              "hint": { "type": "string?" },
              "limit": { "type": "int", "default": 20 },
              "scale": { "type": "double", "default": 1.5 },
              "ratio": { "type": "float", "default": 2 },
              "price": { "type": "decimal", "default": 3 },
              "total": { "type": "long", "default": 4 },
              "busy": { "type": "bool", "default": false },
              "open": { "type": "bool", "default": true },
              "mode": { "type": "Sample.Mode", "default": "bold" },
              "greeting": { "type": "string", "default": "hello" },
              "maybe": "int?",
              "names": "string[]",
              "tag": "object",
              "submit": "command"
            },
            "services": { "searcher": "Sample.ISearcher", "spare": "object" },
            "signals": { "searched": "string", "cleared": {} },
            "content": "results"
          },
          "root": { "type": "Column", "children": [
            { "type": "Label", "text": { "bind": "Caption" } },
            { "type": "TextField", "name": "input", "text": { "bind": "Text", "mode": "twoWay" }, "textChanged": "RaiseSearched" },
            { "type": "Button", "text": "Clear", "clicked": "RaiseCleared" },
            { "type": "Button", "text": "Go", "clicked": { "command": "Submit" } },
            { "type": "Column", "name": "results" }
          ] }
        }
        """;

    /// <summary>A screen that uses the search box, in the same project.</summary>
    private const string Screen = """
        { "class": "Sample.Screen", "viewModel": "Sample.Model", "root":
          { "type": "Column", "children": [
            { "type": "Acme.SearchBox", "name": "search", "caption": "Find", "text": { "bind": "Query", "mode": "twoWay" },
              "searcher": { "bind": "Searcher" }, "spare": { "bind": "Searcher" }, "searched": "Search", "cleared": "Clear", "limit": 5, "mode": "plain",
              "children": [ { "type": "Label", "text": "a result" } ] }
          ] } }
        """;

    /// <summary>The code the layouts bind to.</summary>
    private const string Models = """
        namespace Sample;

        public enum Mode
        {
            Plain,
            Bold,
        }

        public interface ISearcher
        {
        }

        public sealed class Model : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public string Query { get; set; } = "";
            public ISearcher Searcher { get; } = null!;
            public void Search(string text) => PropertyChanged?.Invoke(this, new(nameof(Query)));
            public void Clear() => PropertyChanged?.Invoke(this, new(nameof(Query)));
        }
        """;

    /// <summary>Verifies a control and a screen that uses it compile with no error and no nullable warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlAndScreen_CompileWithoutWarnings()
    {
        var outcome = await AnalyzerRun.RunFiles([new LayoutText(ControlPath, SearchBox), new LayoutText(ScreenPath, Screen)], Models);

        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(Problems(outcome)).IsEmpty();
        await Assert.That(outcome.Compilation.SyntaxTrees.Any(static tree => tree.ToString().Contains("element0.Results.Add(", StringComparison.Ordinal))).IsFalse();
        await Assert.That(outcome.Compilation.SyntaxTrees.Any(static tree => tree.ToString().Contains(".Results.Add(element", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Verifies a control declared in a referenced library is used by its name, its children going to its part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlFromALibrary_IsUsedByName()
    {
        var library = await AnalyzerRun.RunOn(GeneratorRun.Compile(Models), [new LayoutText(ControlPath, SearchBox)], new([]));
        await using var image = new MemoryStream();
        var emitted = library.Compilation.WithAssemblyName("Library").Emit(image);
        var user = GeneratorRun.Compile().AddReferences(MetadataReference.CreateFromImage(image.ToArray()));

        var outcome = await AnalyzerRun.RunOn(user, [new LayoutText(ScreenPath, Screen)], new([]));

        await Assert.That(emitted.Success).IsTrue();
        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(Problems(outcome)).IsEmpty();
    }

    /// <summary>Verifies each wrong declaration is reported, and nothing else goes wrong while reporting it.</summary>
    /// <param name="control">The control member.</param>
    /// <param name="expected">What the message holds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("3", "is an object")]
    [Arguments("""{ "other": 1 }""", "no member other")]
    [Arguments("""{ "properties": [] }""", "are objects")]
    [Arguments("""{ "services": 1 }""", "are objects")]
    [Arguments("""{ "signals": "x" }""", "are objects")]
    [Arguments("""{ "properties": { "width": "int" } }""", "cannot name a member")]
    [Arguments("""{ "properties": { "a b": "int" } }""", "cannot name a member")]
    [Arguments("""{ "properties": { "a": "int", "A": "int" } }""", "declared twice")]
    [Arguments("""{ "properties": { "a": "int" }, "signals": { "aChanged": "int" } }""", "declared twice")]
    [Arguments("""{ "signals": { "a": "int" }, "properties": { "raiseA": "int" } }""", "declared twice")]
    [Arguments("""{ "properties": { "a": {} } }""", "needs a \"type\"")]
    [Arguments("""{ "properties": { "a": 4 } }""", "needs a \"type\"")]
    [Arguments("""{ "properties": { "a": { "type": 4 } } }""", "takes no type")]
    [Arguments("""{ "properties": { "a": { "type": "int", "odd": 1 } } }""", "takes no odd")]
    [Arguments("""{ "signals": { "a": { "type": "int", "required": true } } }""", "takes no required")]
    [Arguments("""{ "properties": { "a": "No.Such" } }""", "There is no type No.Such")]
    [Arguments("""{ "properties": { "a": "No.Such[]" } }""", "There is no type")]
    [Arguments("""{ "properties": { "a": "No.Such?" } }""", "There is no type")]
    [Arguments("""{ "properties": { "a": { "type": "int", "default": "x" } } }""", "is not a int")]
    [Arguments("""{ "properties": { "a": { "type": "int", "default": 1.5 } } }""", "is not a int")]
    [Arguments("""{ "properties": { "a": { "type": "long", "default": true } } }""", "is not a long")]
    [Arguments("""{ "properties": { "a": { "type": "bool", "default": 1 } } }""", "is not a bool")]
    [Arguments("""{ "properties": { "a": { "type": "string", "default": 1 } } }""", "is not a string")]
    [Arguments("""{ "properties": { "a": { "type": "double", "default": null } } }""", "is not a double")]
    [Arguments("""{ "properties": { "a": { "type": "long", "default": 1.5 } } }""", "is not a long")]
    [Arguments("""{ "properties": { "a": { "type": "double", "default": 1e999 } } }""", "is not a double")]
    [Arguments("""{ "properties": { "a": { "type": "float", "default": 1e99 } } }""", "is not a float")]
    [Arguments("""{ "properties": { "a": { "type": "decimal", "default": 1e99 } } }""", "is not a decimal")]
    [Arguments("""{ "properties": { "a": { "type": "Sample.Mode", "default": "odd" } } }""", "is not a Sample.Mode")]
    [Arguments("""{ "properties": { "a": { "type": "object", "default": "odd" } } }""", "is not a object")]
    [Arguments("""{ "content": "nothing" }""", "names no element")]
    [Arguments("""{ "properties": { "part": "int" } }""", "both named Part")]
    public async Task WrongDeclaration_IsReported(string control, string expected)
    {
        var layout = $$"""{ "class": "Acme.Wrong", "control": {{control}}, "root": { "type": "Column", "children": [ { "type": "Label", "name": "part" } ] } }""";

        var outcome = await AnalyzerRun.RunFiles([new LayoutText(ControlPath, layout)], Models);

        await Assert.That(outcome.Ids).Contains("HUI105");
        await Assert.That(string.Join('\n', outcome.Problems.Select(static problem => problem.GetMessage(System.Globalization.CultureInfo.InvariantCulture)))).Contains(expected);
    }

    /// <summary>Verifies a control needs a namespace and takes no view model.</summary>
    /// <param name="head">The members before the control's root.</param>
    /// <param name="expected">The problem reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"class\": \"Plain\", \"control\": {}", "HUI105")]
    [Arguments("\"class\": \"Acme.Wrong\", \"viewModel\": \"Sample.Model\", \"control\": {}", "HUI105")]
    [Arguments("\"control\": {}, \"class\": \"Acme.Wrong\"", "HUI028")]
    public async Task WrongHead_IsReported(string head, string expected)
    {
        var outcome = await AnalyzerRun.RunFiles([new LayoutText(ControlPath, $$"""{ {{head}}, "root": { "type": "Column" } }""")], Models);

        await Assert.That(outcome.Ids).Contains(expected);
    }

    /// <summary>Verifies a control that holds itself, directly or through another, is reported.</summary>
    /// <param name="second">The element the second control holds.</param>
    /// <param name="cyclic">Whether there is a way back.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Acme.First", true)]
    [Arguments("Acme.Second", true)]
    [Arguments("Label", false)]
    public async Task ControlThatHoldsItself_IsReported(string second, bool cyclic)
    {
        var other = $$"""{ "class": "Acme.Second", "control": {}, "root": { "type": "Column", "children": [ { "type": "{{second}}" } ] } }""";

        var outcome = await AnalyzerRun.RunFiles([new LayoutText("/project/First.ui.json", First), new LayoutText("/project/Second.ui.json", other)], Models);

        await Assert.That(outcome.Ids.Contains("HUI106")).IsEqualTo(cyclic);
    }

    /// <summary>Verifies a control with no content part takes no children from a layout, and one with a part takes no item views.</summary>
    /// <param name="control">The control member.</param>
    /// <param name="used">What the screen writes on the control.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{}", "\"children\": []")]
    [Arguments("""{ "content": "part" }""", "\"contentView\": \"Query\"")]
    public async Task ControlThatTakesNoSuchMember_IsReported(string control, string used)
    {
        var declared = $$"""{ "class": "Acme.Box", "control": {{control}}, "root": { "type": "Column", "children": [ { "type": "Column", "name": "part" } ] } }""";
        var screen = $$"""{ "class": "Sample.Screen", "viewModel": "Sample.Model", "root": { "type": "Acme.Box", {{used}} } }""";

        var outcome = await AnalyzerRun.RunFiles([new LayoutText(ControlPath, declared), new LayoutText(ScreenPath, screen)], Models);

        await Assert.That(outcome.Problems.Length).IsGreaterThan(0);
    }

    /// <summary>Verifies the analyzer of a build, which sees what the generator wrote, does not declare a control a second time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyzer_OverWhatWasWritten_ReportsNothing()
    {
        LayoutText[] files = [new(ControlPath, SearchBox), new(ScreenPath, Screen), new("/project/notes.txt", "not a layout")];
        var written = await AnalyzerRun.RunFiles([.. files], Models);

        var again = await AnalyzerRun.RunOn((Microsoft.CodeAnalysis.CSharp.CSharpCompilation)written.Compilation, [.. files], new([]));

        await Assert.That(again.Problems.Select(static problem => problem.ToString())).IsEmpty();
    }

    /// <summary>Verifies a project with no C# of its own declares its controls, and two layouts of one class declare it once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectWithNoCode_DeclaresEachControlOnce()
    {
        const string Box = """{ "class": "Acme.Box", "control": {}, "root": { "type": "Column" } }""";

        var outcome = await AnalyzerRun.RunFiles([new LayoutText(ControlPath, Box), new LayoutText(ScreenPath, Box)]);

        await Assert.That(outcome.Ids).Contains("HUI019");
        await Assert.That(outcome.Compilation.SyntaxTrees.Count(static tree => tree.FilePath.EndsWith("Acme.Box.Control.g.cs", StringComparison.Ordinal))).IsEqualTo(1);
    }

    /// <summary>Verifies a project without the controls library declares nothing and says why.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectWithoutTheControls_DeclaresNothing()
    {
        var outcome = await AnalyzerRun.RunOn(
            GeneratorRun.CompileWithoutHyperPresentation(Models),
            [new LayoutText(ControlPath, SearchBox), new LayoutText("/project/notes.txt", "not a layout")],
            new([]));

        await Assert.That(outcome.Compilation.SyntaxTrees.Any(static tree => tree.FilePath.EndsWith(".Control.g.cs", StringComparison.Ordinal))).IsFalse();
    }

    /// <summary>Verifies an attribute that is not the content mark gives a control no part for children.</summary>
    /// <param name="attribute">The attribute on the control.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[System.Obsolete]")]
    [Arguments("[ContentElement]")]
    [Arguments("[ContentElement(3)]")]
    public async Task OtherAttribute_GivesNoContentPart(string attribute)
    {
        var code = $$"""
            namespace Acme
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class ContentElementAttribute : System.Attribute
                {
                    public ContentElementAttribute() { }
                    public ContentElementAttribute(int place) => Place = place;
                    public int Place { get; }
                }

                {{attribute}}
                public sealed partial class Plain : HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.IPanel,
                    HyperPresentation.Controls.Elements.IComposedControl
                {
                }
            }
            """;

        var outcome = await AnalyzerRun.Run("""{ "class": "Sample.Screen", "root": { "type": "Acme.Plain", "children": [] } }""", code);

        await Assert.That(outcome.Ids).Contains("HUI013");
    }

    /// <summary>Verifies a control's declaration read twice from the same text is the same, so nothing is written again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Declaration_OfTheSameText_IsEqual()
    {
        var file = new LayoutFile(ControlPath, SearchBox);

        var first = ControlReader.Read(file, null)!;
        var second = ControlReader.Read(file, null)!;

        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(null)).IsFalse();
        await Assert.That(first!.Equals(second! with { Content = "Other" })).IsFalse();
    }

    /// <summary>
    /// Verifies a declaration cut short, or with a piece of itself put anywhere in it, is read without a fault: it is declared or
    /// refused, and its problems sit inside the text.
    /// </summary>
    [Test]
    public void Declaration_OfDamagedText_IsReadWithoutAFault()
    {
        var places = Gen.Int[0, SearchBox.Length];

        Gen.Select(places, places, places).Sample(
            static cut =>
            {
                var (from, to, into) = cut;
                var piece = SearchBox[Math.Min(from, to)..Math.Max(from, to)];
                foreach (var text in (string[])[SearchBox[..into], SearchBox.Insert(into, piece), SearchBox.Remove(Math.Min(from, to), piece.Length)])
                {
                    List<ControlProblem> problems = [];
                    _ = ControlReader.Read(new(ControlPath, text), problems);
                    if (problems.Exists(problem => problem.Span.End > text.Length))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzIterations);
    }

    /// <summary>Gets the errors and nullable warnings of what was written.</summary>
    /// <param name="outcome">The run.</param>
    /// <returns>Each with its line.</returns>
    private static IEnumerable<string> Problems(AnalyzerOutcome outcome) =>
        outcome.Compilation.GetDiagnostics()
            .Where(static problem => problem.Severity == DiagnosticSeverity.Error || problem.Id.StartsWith("CS86", StringComparison.Ordinal))
            .Select(static problem => $"{problem} :: {problem.Location.SourceTree?.GetText().Lines[problem.Location.GetLineSpan().StartLinePosition.Line]}");
}
