// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>What one run of the generator gave.</summary>
/// <param name="Problems">What the generator reported.</param>
/// <param name="Compilation">The compilation with the generated code in it.</param>
[DebuggerDisplay("GeneratorOutcome: {Problems.Length} problems")]
internal sealed record GeneratorOutcome(ImmutableArray<Diagnostic> Problems, Compilation Compilation)
{
    /// <summary>Gets the ids of what the generator reported.</summary>
    internal IReadOnlyList<string> Ids => [.. Problems.Select(static problem => problem.Id)];

    /// <summary>Gets the compiler errors of the compilation with the generated code in it.</summary>
    internal IReadOnlyList<string> Errors =>
        [.. Compilation.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.ToString())];

    /// <summary>Gets the source the layout generator wrote, without the element members the element generator adds.</summary>
    internal string Generated =>
        string.Concat(Compilation.SyntaxTrees.Where(static tree => tree.FilePath.Contains(".LayoutGenerator", StringComparison.Ordinal)).Select(static tree => tree.ToString()));
}
