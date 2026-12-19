// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Runs the layout generator and the view analyzer over a layout and some C#, as a build would.</summary>
internal static class GeneratorRun
{
    /// <summary>The path the layout is given.</summary>
    internal const string LayoutPath = "/project/Views/View.ui.json";

    /// <summary>The view model every test layout may bind to.</summary>
    internal const string Model = """
        namespace Sample;

        public sealed class Model
        {
            public System.IObservable<bool> Ready { get; } = null!;
            public ReactiveUI.Primitives.Signals.Signal<bool> Dark { get; } = new();
            public string Title { get; set; } = "";
            public int Count { get; set; }
            public uint Ink { get; set; }
            public double Size { get; set; }
            public void Save() { }
        }
        """;

    /// <summary>Gets the parse options: the newest C#, as the projects use.</summary>
    private static CSharpParseOptions Options { get; } = new(LanguageVersion.Preview);

    /// <summary>Gets the references the compilations are made with: the platform and the assemblies beside the tests.</summary>
    private static ImmutableArray<MetadataReference> References { get; } = MakeReferences();

    /// <summary>
    /// Gets the compilation with the references and no code, which every test compilation is made from.
    /// Each metadata reference holds a copy of its assembly in native memory and each new compilation binds them all again,
    /// so making one per case used up more memory than a small CI machine has.
    /// </summary>
    private static CSharpCompilation SampleBase { get; } =
        CSharpCompilation.Create("Sample", null, References, new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>Gets the compilation with the platform libraries only and no code.</summary>
    private static CSharpCompilation BareBase { get; } = CSharpCompilation.Create("Bare", null, MakeBareReferences(), new(OutputKind.DynamicallyLinkedLibrary));

    /// <summary>Wraps a root element in a layout of the class Sample.View bound to Sample.Model.</summary>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The layout.</returns>
    internal static string Layout(string root) => $$"""{ "class": "Sample.View", "viewModel": "Sample.Model", "root": {{root}} }""";

    /// <summary>Compiles sources against the HyperPresentation references, without running the generator.</summary>
    /// <param name="sources">The C# sources.</param>
    /// <returns>The compilation.</returns>
    internal static CSharpCompilation Compile(params string[] sources)
    {
        var trees = new List<SyntaxTree>();
        foreach (var source in sources)
        {
            trees.Add(CSharpSyntaxTree.ParseText(source, Options));
        }

        return SampleBase.AddSyntaxTrees(trees);
    }

    /// <summary>Compiles sources against the platform libraries only, so HyperPresentation is not referenced.</summary>
    /// <param name="sources">The C# sources.</param>
    /// <returns>The compilation.</returns>
    internal static CSharpCompilation CompileWithoutHyperPresentation(params string[] sources)
    {
        var trees = new List<SyntaxTree>();
        foreach (var source in sources)
        {
            trees.Add(CSharpSyntaxTree.ParseText(source, Options));
        }

        return BareBase.AddSyntaxTrees(trees);
    }

    /// <summary>Compiles sources against no libraries at all, so not even the framework's types are known.</summary>
    /// <param name="sources">The C# sources.</param>
    /// <returns>The compilation.</returns>
    internal static CSharpCompilation CompileWithoutLibraries(params string[] sources) => CompileWith("Empty", [], sources);

    /// <summary>Runs the generators and the layout analyzer over one layout file.</summary>
    /// <param name="layout">The layout file's text.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What the analyzer and the generators reported, and the compilation with what the generators wrote.</returns>
    internal static Task<GeneratorOutcome> Run(string layout, params string[] sources) => RunFiles([new LayoutText(LayoutPath, layout)], sources);

    /// <summary>Runs the generators and the layout analyzer over additional files.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What the analyzer and the generators reported, and the compilation with what the generators wrote.</returns>
    internal static Task<GeneratorOutcome> RunFiles(ImmutableArray<AdditionalText> files, params string[] sources) => RunFiles(files, new([]), sources);

    /// <summary>Runs the generators and the layout analyzer over additional files in a project with MSBuild properties.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="properties">The project's properties.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What the analyzer and the generators reported, and the compilation with what the generators wrote.</returns>
    internal static Task<GeneratorOutcome> RunFiles(ImmutableArray<AdditionalText> files, ProjectProperties properties, params string[] sources) =>
        RunOn(Compile(sources), files, properties);

    /// <summary>Runs the generators and the layout analyzer over additional files and a compilation the caller made.</summary>
    /// <param name="compilation">The project's compilation, made with any references.</param>
    /// <param name="files">The additional files.</param>
    /// <param name="properties">The project's properties.</param>
    /// <returns>What the analyzer and the generators reported, and the compilation with what the generators wrote.</returns>
    internal static async Task<GeneratorOutcome> RunOn(CSharpCompilation compilation, ImmutableArray<AdditionalText> files, ProjectProperties properties)
    {
        var driver = CSharpGeneratorDriver.Create(
            [new LayoutGenerator().AsSourceGenerator(), new ElementGenerator().AsSourceGenerator()],
            files,
            Options,
            properties);
        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generated);
        var analyzed = await compilation.WithAnalyzers([new LayoutAnalyzer()], new AnalyzerOptions(files, properties)).GetAnalyzerDiagnosticsAsync();

        // The generator repeats what the analyzer reports where the compiler would hide the analyzer's, so only what is new counts.
        var repeated = analyzed.Select(static problem => problem.ToString()).ToHashSet(StringComparer.Ordinal);
        return new(analyzed, [.. generated.Where(problem => !repeated.Contains(problem.ToString()))], output);
    }

    /// <summary>Runs the view analyzer over a compilation.</summary>
    /// <param name="compilation">The compilation, with the generated code in it.</param>
    /// <returns>What the analyzer reported.</returns>
    internal static Task<ImmutableArray<Diagnostic>> Analyze(Compilation compilation) =>
        compilation.WithAnalyzers([new BindAnalyzer()]).GetAnalyzerDiagnosticsAsync();

    /// <summary>Compiles sources against the references given.</summary>
    /// <param name="name">The assembly's name.</param>
    /// <param name="references">The references.</param>
    /// <param name="sources">The C# sources.</param>
    /// <returns>The compilation.</returns>
    private static CSharpCompilation CompileWith(string name, List<MetadataReference> references, string[] sources)
    {
        var trees = new List<SyntaxTree>();
        foreach (var source in sources)
        {
            trees.Add(CSharpSyntaxTree.ParseText(source, Options));
        }

        return CSharpCompilation.Create(name, trees, references, new(OutputKind.DynamicallyLinkedLibrary));
    }

    /// <summary>Makes the references of the platform libraries alone.</summary>
    /// <returns>The references.</returns>
    private static List<MetadataReference> MakeBareReferences()
    {
        var references = new List<MetadataReference>();
        foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
        {
            var name = Path.GetFileName(path);
            if (!name.StartsWith("HyperPresentation.", StringComparison.Ordinal) && !name.StartsWith("ReactiveUI.", StringComparison.Ordinal))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return references;
    }

    /// <summary>Makes the references.</summary>
    /// <returns>The references.</returns>
    private static ImmutableArray<MetadataReference> MakeReferences()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var references = new List<MetadataReference>();
        foreach (var path in platform)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        // The test's own folder holds the toolkit's assemblies, copied there by the project references.
        foreach (var path in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
        {
            var name = Path.GetFileName(path);
            if (name.StartsWith("HyperPresentation.", StringComparison.Ordinal) || name.StartsWith("ReactiveUI.", StringComparison.Ordinal))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return [.. references];
    }
}
