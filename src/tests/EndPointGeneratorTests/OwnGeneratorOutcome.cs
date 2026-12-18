// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>What one run of an end point's generator gave.</summary>
/// <param name="Driver">The driver, which a second run continues from.</param>
/// <param name="Output">The compilation with what the generator wrote in it.</param>
/// <param name="Problems">What the generator reported.</param>
[DebuggerDisplay("OwnGeneratorOutcome: {Problems.Length} problems")]
internal sealed record OwnGeneratorOutcome(GeneratorDriver Driver, Compilation Output, ImmutableArray<Diagnostic> Problems)
{
    /// <summary>The end of the name a screen's source files have.</summary>
    private const string ScreenHint = ".icons.g.cs";

    /// <summary>Gets the ids of the problems the generator reported, in the order it reported them.</summary>
    internal string[] Ids => [.. Problems.Select(static problem => problem.Id)];

    /// <summary>Gets the source the generator wrote for screens, or empty when it wrote none.</summary>
    internal string ScreenSource => string.Concat(
        Driver.GetRunResult().Results[0].GeneratedSources
            .Where(static source => source.HintName.EndsWith(ScreenHint, StringComparison.Ordinal))
            .Select(static source => source.SourceText.ToString()));

    /// <summary>Gets the compiler errors of the output, other than the problems the generator reported.</summary>
    internal string[] CompileErrors =>
        [.. Output.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.ToString())];
}
