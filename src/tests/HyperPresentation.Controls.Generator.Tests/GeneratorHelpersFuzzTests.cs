// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the helpers the generator reads layouts and symbols with, over any names, catalogues and projects.</summary>
public sealed class GeneratorHelpersFuzzTests
{
    /// <summary>The types a compilation is asked about.</summary>
    private const string Types = """
        using HyperPresentation.Controls.Elements;

        class Counts : System.IObservable<int>, System.IObserver<int>
        {
            public System.IDisposable Subscribe(System.IObserver<int> observer) => null!;
            public void OnNext(int value) { }
            public void OnError(System.Exception error) { }
            public void OnCompleted() { }
        }

        class Command : System.Windows.Input.ICommand
        {
            public event System.EventHandler CanExecuteChanged = null!;
            public bool CanExecute(object parameter) => true;
            public void Execute(object parameter) { }
        }

        class Notifying : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged = null!;
        }

        [GeneratedElement(ElementShape.Rows)]
        partial class Marked { }

        [GeneratedElement]
        partial class Bare { }

        [System.Obsolete]
        class Plain : System.Collections.Generic.List<string> { }
        """;

    /// <summary>The path the layouts are given.</summary>
    private const string ViewPath = "/project/Views/View.ui.json";

    /// <summary>The element interfaces, as a project without the framework's libraries declares them.</summary>
    private static readonly string[] Stubs =
    [
        "namespace HyperPresentation.Controls.Elements { public interface IElement { } }",
        "namespace HyperPresentation.Controls.Elements { public interface IPanel { } }",
        "class Counts { } class Command { } class Notifying { } class Marked { } class Bare { } class Plain { }",
    ];

    /// <summary>The names of the types asked about.</summary>
    private static readonly string[] Names = ["Counts", "Command", "Notifying", "Marked", "Bare", "Plain"];

    /// <summary>Gets class names and paths, few so they often repeat.</summary>
    private static Gen<string> Words { get; } = Gen.OneOf("A", "B", "C");

    /// <summary>Verifies the symbol queries answer for any type, with and without the libraries that hold the interfaces they look for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyProject_AnswersWhatItsTypesAre()
    {
        var checkedCases = 0;
        var full = GeneratorRun.Compile(Types);
        var bare = new CSharpCompilation[1 << Stubs.Length];
        for (var mask = 0; mask < bare.Length; mask++)
        {
            bare[mask] = GeneratorRun.CompileWithoutLibraries([Stubs[^1], .. Stubs.Take(Stubs.Length - 1).Where((_, index) => (mask & (1 << index)) != 0)]);
        }

        Gen.Select(Gen.Bool, Gen.Int[0, bare.Length - 1], Gen.Int[0, Names.Length - 1]).Sample(
            (whole, mask, name) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var compilation = whole ? full : bare[mask];
                var symbols = KnownSymbols.From(compilation);
                var declaresBoth = (mask & 1) != 0 && (mask & (1 + 1)) != 0;
                if (symbols is null)
                {
                    return !whole && !declaresBoth;
                }

                var type = compilation.GetTypeByMetadataName(Names[name])!;
                var marker = compilation.GetTypeByMetadataName(ElementGenerator.AttributeName);
                var shape = KnownSymbols.MarkedShape(type, marker);
                return (whole || declaresBoth)
                    && symbols.Notifies(type) == (whole && Names[name] == "Notifying")
                    && symbols.IsCommand(type) == (whole && Names[name] == "Command")
                    && symbols.ItemsOf(type) is not null == (whole && Names[name] == "Plain")
                    && symbols.ObservedBy(type) is not null == (whole && Names[name] == "Counts")
                    && symbols.ObserverOf(type) is not null == (whole && Names[name] == "Counts")
                    && (shape >= 0) == (whole && Names[name] == "Marked");
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a layout repeats a class exactly when an earlier layout of the catalogue builds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCatalogue_FindsTheRepeats()
    {
        var checkedCases = 0;
        var views = Gen.Select(Words, Words, static (path, name) => new LayoutView(path, name, string.Empty)).Array[0, 4];
        Gen.Select(views, Words, Words).Sample(
            (catalog, path, name) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var earlier = catalog.TakeWhile(view => view.Path != path);
                return LayoutCatalog.Repeats(catalog, path, name) == earlier.Any(view => view.ClassName == name);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that without the controls referenced every layout is refused with one report, whatever it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLayout_WithoutTheControls_IsRefused()
    {
        var checkedCases = 0;
        Gen.OneOf(Gen.String, Gen.OneOf(string.Empty, "{}", "{\"class\":\"Sample.View\"}")).Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var problems = new List<Diagnostic>();
                var refused = LayoutReader.Read(new(ViewPath, text), null, [], string.Empty, problems.Add) is null
                    && LayoutReader.Read(new(ViewPath, text), null, [], string.Empty) is null;

                // A stream closed twice gives its buffer back once.
                var stream = new LayoutStream(text);
                stream.Dispose();
                stream.Dispose();
                return refused && problems.Count == 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a report points at its place in the file, whatever characters of any width come before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextBeforeAProblem_LeavesTheReportAtItsPlace()
    {
        var checkedCases = 0;
        var symbols = KnownSymbols.From(GeneratorRun.Compile(GeneratorRun.Model))!;
        Gen.OneOf("a", " ", "é", "€", "😀").Array[0, 8].Select(string.Concat).Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var layout = GeneratorRun.Layout($$"""{ "type": "Button", "text": "{{text}}", "nope": 1 }""");
                var problems = new List<Diagnostic>();
                _ = LayoutReader.Read(new(ViewPath, layout), symbols, [], string.Empty, problems.Add);
                if (problems is not [{ } problem] || problem.Location.GetLineSpan().StartLinePosition.Character != layout.IndexOf("\"nope\"", StringComparison.Ordinal))
                {
                    return false;
                }

                // A syntax error is placed by the reader's count of bytes, which is turned back into characters.
                var broken = GeneratorRun.Layout($$"""{ "type": "Button", "text": "{{text}}" ] }""");
                problems.Clear();
                _ = LayoutReader.Read(new("/project/Views/View.ui.json", broken), symbols, [], string.Empty, problems.Add);
                return problems is [{ } invalid] && invalid.Location.GetLineSpan().StartLinePosition.Character == broken.IndexOf(']', StringComparison.Ordinal);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies camel casing lowers the first letter and nothing else, and identifiers are those the compiler takes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_IsCasedAndJudged()
    {
        var checkedCases = 0;
        Gen.OneOf(Gen.String, Gen.String[Gen.Char["aB_1 é"], 0, 6], Gen.OneOf("class", "Class", "int", "value")).Sample(
            name =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var camel = Generator.Names.Camel(name);
                var cased = name.Length == 0 ? camel.Length == 0 : camel == $"{char.ToLowerInvariant(name[0])}{name[1..]}";
                var identifier = SyntaxFacts.IsValidIdentifier(name) && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None;
                return cased && Generator.Names.IsIdentifier(name) == identifier;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
