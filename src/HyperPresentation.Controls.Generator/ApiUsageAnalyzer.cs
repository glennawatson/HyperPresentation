// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reports C# that compiles and then fails or is changed at run time: a constant outside the limits a property or parameter
/// declares, and an element added to a second place in a tree. It derives from <see cref="DiagnosticAnalyzer"/> because the
/// compiler runs only that.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ApiUsageAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [Diagnostics.ArgumentOutOfLimits, Diagnostics.ArgumentUnchecked, Diagnostics.PatternUnsupported, Diagnostics.AddedTwice];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(ApiUsageChecks.CheckPattern, SymbolKind.Property);
        context.RegisterCompilationStartAction(static start =>
        {
            if (KnownSymbols.From(start.Compilation) is not { } symbols)
            {
                return;
            }

            start.RegisterOperationAction(node => ApiUsageChecks.CheckAssignment(in node, symbols), OperationKind.SimpleAssignment);
            start.RegisterOperationAction(node => ApiUsageChecks.CheckArguments(in node, symbols), OperationKind.Invocation, OperationKind.ObjectCreation);
            start.RegisterOperationAction(node => ApiUsageChecks.CheckAdds(in node, symbols), OperationKind.Block);
        });
    }
}
