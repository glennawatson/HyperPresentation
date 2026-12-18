// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>What one run of the generators and the layout analyzer gave.</summary>
/// <param name="Problems">What the layout analyzer reported.</param>
/// <param name="GeneratorProblems">What the generators reported that the analyzer did not, which is always nothing.</param>
/// <param name="Compilation">The compilation with the generated code in it.</param>
[DebuggerDisplay("GeneratorOutcome: {Problems.Length} problems")]
internal sealed record GeneratorOutcome(ImmutableArray<Diagnostic> Problems, ImmutableArray<Diagnostic> GeneratorProblems, Compilation Compilation)
{
    /// <summary>Gets the ids of what the layout analyzer reported.</summary>
    internal IReadOnlyList<string> Ids => [.. Problems.Select(static problem => problem.Id)];

    /// <summary>Gets the compiler errors of the compilation with the generated code in it.</summary>
    internal IReadOnlyList<string> Errors =>
        [.. Compilation.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.ToString())];

    /// <summary>Gets the source the layout generator wrote, without the element members the element generator adds.</summary>
    internal string Generated => SourceOf(".LayoutGenerator");

    /// <summary>Gets the element members the element generator wrote.</summary>
    internal string Elements => SourceOf(".ElementGenerator");

    /// <summary>Gets the source one generator wrote, found by the generator's name in the files' paths.</summary>
    /// <param name="generator">A part of the generator's name, as it appears in a generated file's path.</param>
    /// <returns>The source.</returns>
    private string SourceOf(string generator) =>
        string.Concat(Compilation.SyntaxTrees.Where(tree => tree.FilePath.Contains(generator, StringComparison.Ordinal)).Select(static tree => tree.ToString()));
}
