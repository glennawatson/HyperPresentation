// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>
/// Checks every <c>*.ui.json</c> layout against the compilation and reports each problem at its place in the file: an unknown
/// element, property or view model member, a binding whose types do not fit, a missing view, and the rest. The checks are the
/// ones <c>LayoutGenerator</c> makes while it reads a layout, by the same code, so the two never disagree; the generator reports
/// nothing and only declares the class of a layout with an error.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LayoutAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        Diagnostics.InvalidJson,
        Diagnostics.InvalidClass,
        Diagnostics.UnknownElement,
        Diagnostics.UnknownProperty,
        Diagnostics.WrongValue,
        Diagnostics.DuplicateName,
        Diagnostics.InvalidName,
        Diagnostics.ViewModelNotFound,
        Diagnostics.MemberNotFound,
        Diagnostics.BindingMismatch,
        Diagnostics.NotTwoWay,
        Diagnostics.BadEventTarget,
        Diagnostics.ChildrenNotAllowed,
        Diagnostics.NoViewModel,
        Diagnostics.ReadOnce,
        Diagnostics.UnknownEnumMember,
        Diagnostics.NotConstructible,
        Diagnostics.MissingRoot,
        Diagnostics.DuplicateClass,
        Diagnostics.NoControls,
        Diagnostics.UnknownMember,
        Diagnostics.NoView,
        Diagnostics.AmbiguousView,
        Diagnostics.NotCommand,
        Diagnostics.NotItems,
        Diagnostics.NotInteraction,
        Diagnostics.NotViewHolder,
        Diagnostics.MemberOrder,
        Diagnostics.OutOfRange,
        Diagnostics.PatternUnchecked,
        Diagnostics.WrittenTwice,
        Diagnostics.Contradiction,
        Diagnostics.RequiredMissing,
        Diagnostics.WrongCommandValue,
        Diagnostics.CommandWithoutValue,
        Diagnostics.InvalidControl,
        Diagnostics.ControlCycle,
    ];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var catalog = LayoutChecks.Catalog(start.Options.AdditionalFiles, start.CancellationToken);
            if (catalog is null)
            {
                return;
            }

            var controls = LayoutChecks.Controls(start.Options.AdditionalFiles, start.CancellationToken);
            var compilation = ControlCompilation.With(start.Compilation, controls, start.CancellationToken);
            var symbols = KnownSymbols.From(compilation);
            var translate = TranslateReader.ProjectMethod(start.Options.AnalyzerConfigOptionsProvider);
            start.RegisterAdditionalFileAction(file =>
            {
                LayoutChecks.Check(in file, symbols, catalog, translate);
                if (symbols is not null && LayoutChecks.IsLayout(file.AdditionalFile))
                {
                    ControlAnalysis.Check(LayoutChecks.Open(file.AdditionalFile, file.CancellationToken), compilation, controls, file.ReportDiagnostic);
                }
            });
        });
    }
}
