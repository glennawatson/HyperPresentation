// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Runs the analyzers over layouts and C#, beside the generators, as a build would.</summary>
internal static class AnalyzerRun
{
    /// <summary>Runs the layout analyzer and the generators over one layout file.</summary>
    /// <param name="layout">The layout file's text.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What was reported and written.</returns>
    internal static Task<AnalyzerOutcome> Run(string layout, params string[] sources) => RunFiles([new LayoutText(GeneratorRun.LayoutPath, layout)], sources);

    /// <summary>Runs the layout analyzer and the generators over additional files.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What was reported and written.</returns>
    internal static Task<AnalyzerOutcome> RunFiles(ImmutableArray<AdditionalText> files, params string[] sources) => RunFiles(files, new([]), sources);

    /// <summary>Runs the layout analyzer and the generators over additional files in a project with MSBuild properties.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="properties">The project's properties.</param>
    /// <param name="sources">The project's C# files.</param>
    /// <returns>What was reported and written.</returns>
    internal static Task<AnalyzerOutcome> RunFiles(ImmutableArray<AdditionalText> files, ProjectProperties properties, params string[] sources) =>
        RunOn(GeneratorRun.Compile(sources), files, properties);

    /// <summary>Runs the layout analyzer and the generators over the hub layout beside the item, special item and choice layouts.</summary>
    /// <param name="hub">The hub layout.</param>
    /// <returns>What was reported and written.</returns>
    internal static Task<AnalyzerOutcome> RunHub(string hub) => RunFiles(BindingSamples.Files(hub), BindingSamples.Models);

    /// <summary>Runs the layout analyzer and the generators over additional files and a compilation the caller made.</summary>
    /// <param name="compilation">The project's compilation, made with any references.</param>
    /// <param name="files">The additional files.</param>
    /// <param name="properties">The project's properties.</param>
    /// <returns>What was reported and written.</returns>
    internal static async Task<AnalyzerOutcome> RunOn(CSharpCompilation compilation, ImmutableArray<AdditionalText> files, ProjectProperties properties)
    {
        var problems = await compilation.WithAnalyzers([new LayoutAnalyzer()], new AnalyzerOptions(files, properties)).GetAnalyzerDiagnosticsAsync();
        return new(problems, GeneratorRun.RunOn(compilation, files, properties));
    }

    /// <summary>Runs the analyzer of <c>Bind</c> calls over a compilation.</summary>
    /// <param name="compilation">The compilation, with the generated code in it.</param>
    /// <returns>What the analyzer reported.</returns>
    internal static Task<ImmutableArray<Diagnostic>> Analyze(Compilation compilation) =>
        compilation.WithAnalyzers([new BindAnalyzer()]).GetAnalyzerDiagnosticsAsync();
}
