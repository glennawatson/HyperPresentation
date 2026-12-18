// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Icons.Tests;

/// <summary>Runs the generator of the end point a project tests over layouts and manifests, as a build would.</summary>
internal static class OwnGeneratorRun
{
    /// <summary>The platform's assemblies and the toolkit's, which the tests run on, as references.</summary>
    private static readonly ImmutableArray<MetadataReference> References = MakeReferences();

    /// <summary>Gets the parse options: the newest C#.</summary>
    private static CSharpParseOptions Options { get; } = new(LanguageVersion.Preview);

    /// <summary>Makes a compilation of a source.</summary>
    /// <param name="source">The C# source.</param>
    /// <returns>The compilation.</returns>
    internal static CSharpCompilation Compile(string source) =>
        CSharpCompilation.Create("Sample", [CSharpSyntaxTree.ParseText(source, Options)], References, new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>Adds a source to a compilation.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="source">The C# source.</param>
    /// <returns>The compilation with the source in it.</returns>
    internal static Compilation Add(Compilation compilation, string source) => compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, Options));

    /// <summary>Runs the generator for the first time in a project with settings.</summary>
    /// <param name="files">The layouts and manifests.</param>
    /// <param name="properties">The project's settings, by their build property names.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static OwnGeneratorOutcome Run(IReadOnlyList<AdditionalText> files, Dictionary<string, string> properties, Compilation compilation)
    {
        var driver = CSharpGeneratorDriver.Create(
            [OwnEndPoint.Generator().AsSourceGenerator()],
            files,
            Options,
            new ProjectProperties(properties),
            new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        return Continue(driver, compilation);
    }

    /// <summary>Runs the generator for the first time in a project with no settings.</summary>
    /// <param name="files">The layouts and manifests.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static OwnGeneratorOutcome Run(IReadOnlyList<AdditionalText> files, Compilation compilation) => Run(files, [], compilation);

    /// <summary>Runs a generator again after the additional files changed.</summary>
    /// <param name="previous">The run before.</param>
    /// <param name="removed">The files that went.</param>
    /// <param name="added">The files that came.</param>
    /// <param name="compilation">The project's code.</param>
    /// <returns>What the generator gave.</returns>
    internal static OwnGeneratorOutcome Again(OwnGeneratorOutcome previous, IReadOnlyList<LayoutText> removed, IReadOnlyList<LayoutText> added, Compilation compilation) =>
        Continue(previous.Driver.RemoveAdditionalTexts([.. removed]).AddAdditionalTexts([.. added]), compilation);

    /// <summary>Runs the driver over a compilation.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns>What the generator gave.</returns>
    private static OwnGeneratorOutcome Continue(GeneratorDriver driver, Compilation compilation)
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
            // The generators hold copies of the baked format that the compiled project must not see twice.
            var name = Path.GetFileName(path);
            if (!name.StartsWith("HyperPresentation.Platform.", StringComparison.Ordinal))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return [.. references];
    }
}
