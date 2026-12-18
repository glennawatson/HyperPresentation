// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// What reading one layout needs: the types to check against, the file, and the other layouts' views. It lives only while one
/// layout is read; nothing of it leaves the read but plain values. The generator reads without a report and only learns whether
/// the layout failed; <see cref="LayoutAnalyzer"/> reads the same way with a report, so the problems reach the user from the
/// analyzer, never from the generator.
/// </summary>
[DebuggerDisplay("LayoutContext: {Path}")]
internal sealed class LayoutContext
{
    /// <summary>Takes each problem, or <see langword="null"/> when the reader only needs to know whether the layout failed.</summary>
    private readonly Action<Diagnostic>? _report;

    /// <summary>The file's text.</summary>
    private readonly string _text;

    /// <summary>The file's text for locations, made only when a problem is reported.</summary>
    private SourceText? _source;

    /// <summary>Initializes a new instance of the <see cref="LayoutContext"/> class.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    /// <param name="report">Takes each problem, or <see langword="null"/> to report nothing.</param>
    /// <param name="token">Cancels the read.</param>
    internal LayoutContext(LayoutFile file, KnownSymbols symbols, LayoutView[] catalog, Action<Diagnostic>? report, CancellationToken token)
    {
        Token = token;
        Path = file.Path;
        _text = file.Text;
        Symbols = symbols;
        Catalog = catalog;
        _report = report;
        Model = symbols.Compilation.ObjectType;
        Within = symbols.Compilation.Assembly;
    }

    /// <summary>Gets what cancels the read.</summary>
    internal CancellationToken Token { get; }

    /// <summary>Gets the file's path.</summary>
    internal string Path { get; }

    /// <summary>Gets the known types.</summary>
    internal KnownSymbols Symbols { get; }

    /// <summary>Gets the views of every layout in the compilation.</summary>
    internal LayoutView[] Catalog { get; }

    /// <summary>Gets the names given to elements so far.</summary>
    internal HashSet<string> Names { get; } = [];

    /// <summary>Gets the view model type, or <see cref="object"/> when the layout names none.</summary>
    internal INamedTypeSymbol Model { get; private set; }

    /// <summary>Gets where the generated code reads members from: the assembly, or a control's own class, which reaches its private members.</summary>
    internal ISymbol Within { get; private set; }

    /// <summary>Gets a value indicating whether the layout names a view model.</summary>
    internal bool HasViewModel { get; private set; }

    /// <summary>Gets or sets the number of items in the list last read, or -1 when none has been.</summary>
    internal int ListCount { get; set; } = -1;

    /// <summary>Gets or sets the translation the layout's text goes through, as C# that names the method, or empty for none.</summary>
    internal string Translate { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether an error was found.</summary>
    internal bool Failed { get; set; }

    /// <summary>Takes the view model type the layout names.</summary>
    /// <param name="type">The type.</param>
    internal void UseViewModel(INamedTypeSymbol type)
    {
        Model = type;
        HasViewModel = true;
    }

    /// <summary>Makes the control a layout declares what its tree binds to, from inside its own class.</summary>
    /// <param name="control">The control's class.</param>
    internal void UseControl(INamedTypeSymbol control)
    {
        UseViewModel(control);
        Within = control;
    }

    /// <summary>Notes a problem at a place in the file, and reports it when the reader was given a report.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="span">The place.</param>
    /// <param name="arguments">The message's arguments.</param>
    internal void Report(DiagnosticDescriptor rule, TextSpan span, params object[] arguments)
    {
        Failed |= rule.DefaultSeverity == DiagnosticSeverity.Error;
        if (_report is not { } report)
        {
            return;
        }

        var source = _source ??= SourceText.From(_text);
        var bounded = TextSpan.FromBounds(Math.Min(span.Start, source.Length), Math.Min(span.End, source.Length));
        report(Diagnostic.Create(rule, Location.Create(Path, bounded, source.Lines.GetLinePositionSpan(bounded)), arguments));
    }
}
