// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Checks every <c>*.ui.json</c> layout against the compilation and reports each problem at its place in the file: an unknown
/// element, property or view model member, a binding whose types do not fit, a missing view, and the rest. The checks are the
/// ones <see cref="LayoutGenerator"/> makes while it reads a layout, so the two never disagree; the generator reports nothing
/// and writes no class for a layout with an error.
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
            var catalog = Catalog(start.Options.AdditionalFiles, start.CancellationToken);
            if (catalog is null)
            {
                return;
            }

            var controls = Controls(start.Options.AdditionalFiles, start.CancellationToken);
            var compilation = ControlCompilation.With(start.Compilation, controls, start.CancellationToken);
            var symbols = KnownSymbols.From(compilation);
            var translate = TranslateReader.ProjectMethod(start.Options.AnalyzerConfigOptionsProvider);
            start.RegisterAdditionalFileAction(file =>
            {
                Check(in file, symbols, catalog, translate);
                if (symbols is not null && IsLayout(file.AdditionalFile))
                {
                    ControlAnalysis.Check(Open(file.AdditionalFile, file.CancellationToken), compilation, controls, file.ReportDiagnostic);
                }
            });
        });
    }

    /// <summary>Reads the head of every layout, in file order, as the generator does.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The views, or <see langword="null"/> when the project has no layouts.</returns>
    private static LayoutView[]? Catalog(ImmutableArray<AdditionalText> files, CancellationToken token)
    {
        using var views = new ArrayBuilder<LayoutView>();
        var layouts = 0;
        foreach (var file in files)
        {
            if (!IsLayout(file))
            {
                continue;
            }

            layouts++;
            if (LayoutCatalog.Read(Open(file, token)) is { } view)
            {
                views.Add(view);
            }
        }

        return layouts == 0 ? null : views.ToArray();
    }

    /// <summary>Reads the controls the layouts declare.</summary>
    /// <param name="files">The additional files.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The controls.</returns>
    private static List<ControlDeclaration> Controls(ImmutableArray<AdditionalText> files, CancellationToken token)
    {
        var controls = new List<ControlDeclaration>();
        foreach (var file in files)
        {
            if (IsLayout(file) && ControlReader.Read(Open(file, token), null) is { } control)
            {
                controls.Add(control);
            }
        }

        return controls;
    }

    /// <summary>Checks one additional file when it is a layout.</summary>
    /// <param name="context">The file and where its problems go.</param>
    /// <param name="symbols">The known types, or <see langword="null"/> when HyperPresentation.Controls is not referenced.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    /// <param name="translate">The translation the project names for every layout, or empty for none.</param>
    private static void Check(in AdditionalFileAnalysisContext context, KnownSymbols? symbols, LayoutView[] catalog, string translate)
    {
        if (!IsLayout(context.AdditionalFile))
        {
            return;
        }

        _ = LayoutReader.Read(Open(context.AdditionalFile, context.CancellationToken), symbols, catalog, translate, context.ReportDiagnostic, context.CancellationToken);
    }

    /// <summary>Gets whether an additional file is a layout.</summary>
    /// <param name="file">The file.</param>
    /// <returns><see langword="true"/> for a <c>*.ui.json</c> file.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static bool IsLayout(AdditionalText file) => LayoutGenerator.IsLayout(file.Path);

    /// <summary>Reads a layout file's text.</summary>
    /// <param name="file">The file.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The layout file.</returns>
    private static LayoutFile Open(AdditionalText file, CancellationToken token) => new(file.Path, file.GetText(token)?.ToString() ?? string.Empty);
}
