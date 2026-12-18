// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Icons.Tests;

/// <summary>Runs an end point's generator over layouts and manifests as a build would.</summary>
internal static class IconGeneratorRun
{
    /// <summary>The platform's assemblies and the toolkit's, which the tests run on, as references.</summary>
    private static readonly ImmutableArray<MetadataReference> References = MakeReferences();

    /// <summary>Gets the parse options: the newest C#.</summary>
    private static CSharpParseOptions Options { get; } = new(LanguageVersion.Preview);

    /// <summary>Adds a source to a compilation.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="source">The C# source.</param>
    /// <returns>The compilation with the source in it.</returns>
    internal static Compilation Add(Compilation compilation, string source) => compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, Options));

    /// <summary>Makes a compilation of sources.</summary>
    /// <param name="sources">The C# sources.</param>
    /// <returns>The compilation.</returns>
    internal static CSharpCompilation Compile(params string[] sources) =>
        CSharpCompilation.Create(
            "Sample",
            sources.Select(static source => CSharpSyntaxTree.ParseText(source, Options)),
            References,
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>Runs a generator for the first time.</summary>
    /// <param name="target">The end point's format.</param>
    /// <param name="files">The layouts and manifests.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static IconRun Run(BakeTarget target, IReadOnlyList<AdditionalText> files, Compilation compilation) =>
        Run(target, files, [], compilation);

    /// <summary>Runs a generator for the first time in a project with settings.</summary>
    /// <param name="target">The end point's format.</param>
    /// <param name="files">The layouts and manifests.</param>
    /// <param name="properties">The project's settings, by their build property names.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static IconRun Run(BakeTarget target, IReadOnlyList<AdditionalText> files, Dictionary<string, string> properties, Compilation compilation)
    {
        var driver = CSharpGeneratorDriver.Create(
            [EndPointGenerators.For(target).AsSourceGenerator()],
            files,
            Options,
            new ProjectProperties(properties),
            new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        return Continue(driver, compilation);
    }

    /// <summary>Runs the generator of shared libraries for the first time.</summary>
    /// <param name="files">The layouts and manifests.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static IconRun RunShared(IReadOnlyList<AdditionalText> files, Compilation compilation) =>
        Continue(
            CSharpGeneratorDriver.Create(
                [EndPointGenerators.Shared().AsSourceGenerator()],
                files,
                Options,
                new ProjectProperties([]),
                new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true)),
            compilation);

    /// <summary>Runs a generator again after a change.</summary>
    /// <param name="previous">The run before.</param>
    /// <param name="compilation">The project's code after the change.</param>
    /// <returns>What the generator gave.</returns>
    internal static IconRun Again(IconRun previous, Compilation compilation) => Continue(previous.Driver, compilation);

    /// <summary>Runs a generator again after the additional files changed.</summary>
    /// <param name="previous">The run before.</param>
    /// <param name="removed">The files that went.</param>
    /// <param name="added">The files that came.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static IconRun Again(IconRun previous, IReadOnlyList<LayoutText> removed, IReadOnlyList<LayoutText> added, Compilation compilation) =>
        Continue(previous.Driver.RemoveAdditionalTexts([.. removed]).AddAdditionalTexts([.. added]), compilation);

    /// <summary>Runs the driver over a compilation.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns>What the generator gave.</returns>
    private static IconRun Continue(GeneratorDriver driver, Compilation compilation)
    {
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var problems);
        return new(driver, output, problems);
    }

    /// <summary>Makes the references.</summary>
    /// <returns>The references.</returns>
    private static ImmutableArray<MetadataReference> MakeReferences()
    {
        var references = new List<MetadataReference>();
        foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
        {
            // The generators and the bake hold copies of the baked format that the compiled project must not see twice.
            var name = Path.GetFileName(path);
            if (!name.StartsWith("HyperPresentation.Platform.", StringComparison.Ordinal) && !name.StartsWith("HyperPresentation.Icons.", StringComparison.Ordinal))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return [.. references];
    }
}
