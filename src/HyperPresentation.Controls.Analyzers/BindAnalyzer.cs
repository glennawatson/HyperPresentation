// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>
/// Reports a call to a generated view's <c>Bind</c> whose result is dropped. The result holds the subscriptions that link the view
/// to its view model; dropped, they are never disposed, so the view model's observables keep the view and its elements alive.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BindAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The interface every generated view that binds a view model implements.</summary>
    private const string ViewInterface = "HyperPresentation.Controls.Declarative.IView`1";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Diagnostics.BindDiscarded];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName(ViewInterface) is not { } view)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(node => BindChecks.Check(in node, view), SyntaxKind.InvocationExpression);
        });
    }
}
