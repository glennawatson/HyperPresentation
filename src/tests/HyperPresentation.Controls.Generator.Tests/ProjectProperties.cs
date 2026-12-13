// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>The MSBuild properties a project shows the generators, as the analyzer config the compiler builds from them.</summary>
/// <param name="values">The properties, keyed as the compiler keys them, such as <c>build_property.Name</c>.</param>
[DebuggerDisplay("ProjectProperties")]
internal sealed class ProjectProperties(Dictionary<string, string> values) : AnalyzerConfigOptionsProvider
{
    /// <summary>The project's properties.</summary>
    private readonly PropertyValues _values = new(values);

    /// <inheritdoc/>
    public override AnalyzerConfigOptions GlobalOptions => _values;

    /// <inheritdoc/>
    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => PropertyValues.Empty;

    /// <inheritdoc/>
    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => PropertyValues.Empty;
}
