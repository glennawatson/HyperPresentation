// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>Reports everything wrong with a project's <c>app.ui.json</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AppDescriptionAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        AppDescriptionDiagnostics.NotJson, AppDescriptionDiagnostics.UnknownMember, AppDescriptionDiagnostics.WrongShape,
        AppDescriptionDiagnostics.Missing, AppDescriptionDiagnostics.BadValue, AppDescriptionDiagnostics.Duplicate,
        AppDescriptionDiagnostics.Contradiction, AppDescriptionDiagnostics.NoEffect, AppDescriptionDiagnostics.NoLayout,
    ];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(AppDescriptionChecks.Check);
    }
}
