// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>What one run of the layout analyzer and the generators gave.</summary>
/// <param name="Problems">What the layout analyzer reported.</param>
/// <param name="Written">What the generators gave for the same project.</param>
[DebuggerDisplay("AnalyzerOutcome: {Problems.Length} problems")]
internal sealed record AnalyzerOutcome(ImmutableArray<Diagnostic> Problems, GeneratorOutcome Written)
{
    /// <summary>Gets the ids of what the layout analyzer reported.</summary>
    internal IReadOnlyList<string> Ids => [.. Problems.Select(static problem => problem.Id)];

    /// <summary>Gets what the generators reported, which is always nothing.</summary>
    internal ImmutableArray<Diagnostic> GeneratorProblems => Written.GeneratorProblems;

    /// <summary>Gets the compilation with the generated code in it.</summary>
    internal Compilation Compilation => Written.Compilation;

    /// <summary>Gets the compiler errors of the compilation with the generated code in it.</summary>
    internal IReadOnlyList<string> Errors => Written.Errors;

    /// <summary>Gets the source the layout generator wrote, without the element members the element generator adds.</summary>
    internal string Generated => Written.Generated;

    /// <summary>Gets the element members the element generator wrote.</summary>
    internal string Elements => Written.Elements;
}
