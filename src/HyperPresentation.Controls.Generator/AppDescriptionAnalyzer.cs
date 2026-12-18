// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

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
        context.RegisterCompilationAction(Check);
    }

    /// <summary>Checks every description file of a project.</summary>
    /// <param name="context">The compilation.</param>
    private static void Check(CompilationAnalysisContext context)
    {
        var first = string.Empty;
        foreach (var file in context.Options.AdditionalFiles)
        {
            if (!AppDescriptionReader.IsDescriptionFile(file.Path) || file.GetText(context.CancellationToken) is not { } text)
            {
                continue;
            }

            if (first.Length > 0)
            {
                Report(context, file.Path, text, new(AppProblemKind.Contradiction, $"a project has one {AppDescriptionReader.FileName}; {first} is another", 0, 0));
                continue;
            }

            first = file.Path;
            var problems = new List<AppProblem>();
            var description = AppDescriptionReader.Read(text.ToString(), problems);
            foreach (var problem in problems)
            {
                Report(context, file.Path, text, problem);
            }

            CheckLayout(context, file.Path, text, description.MainLayout);
        }
    }

    /// <summary>Checks the main layout is one of the project's.</summary>
    /// <param name="context">The compilation.</param>
    /// <param name="path">The description's path.</param>
    /// <param name="text">The description's text.</param>
    /// <param name="layout">The layout named, relative to the description, or empty.</param>
    private static void CheckLayout(in CompilationAnalysisContext context, string path, SourceText text, string layout)
    {
        if (layout.Length == 0 || AppDescriptionReader.IsDescriptionFile(layout))
        {
            return;
        }

        var normal = path.Replace('\\', '/');
        var expected = normal.Substring(0, normal.Length - AppDescriptionReader.FileName.Length) + layout.Replace('\\', '/');
        foreach (var file in context.Options.AdditionalFiles)
        {
            if (string.Equals(file.Path.Replace('\\', '/'), expected, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        var at = Math.Max(0, text.ToString().IndexOf($"\"{layout}\"", StringComparison.Ordinal));
        var place = new TextSpan(at, 0);
        context.ReportDiagnostic(Diagnostic.Create(
            AppDescriptionDiagnostics.NoLayout,
            Location.Create(path, place, text.Lines.GetLinePositionSpan(place)),
            $"\"mainLayout\" is \"{layout}\", which is not a layout of the project"));
    }

    /// <summary>Reports one problem at its place.</summary>
    /// <param name="context">The compilation.</param>
    /// <param name="path">The file.</param>
    /// <param name="text">The file's text.</param>
    /// <param name="problem">The problem.</param>
    private static void Report(in CompilationAnalysisContext context, string path, SourceText text, AppProblem problem)
    {
        var span = new TextSpan(Math.Min(problem.Start, text.Length), Math.Min(problem.Length, Math.Max(0, text.Length - problem.Start)));
        context.ReportDiagnostic(Diagnostic.Create(
            AppDescriptionDiagnostics.For(problem.Kind),
            Location.Create(path, span, text.Lines.GetLinePositionSpan(span)),
            problem.Message));
    }
}
