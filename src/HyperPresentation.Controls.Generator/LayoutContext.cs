// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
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

    /// <summary>Initializes a new instance of the <see cref="LayoutContext"/> class that reports nothing.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    internal LayoutContext(LayoutFile file, KnownSymbols symbols, LayoutView[] catalog)
        : this(file, symbols, catalog, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LayoutContext"/> class.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    /// <param name="report">Takes each problem, or <see langword="null"/> to report nothing.</param>
    internal LayoutContext(LayoutFile file, KnownSymbols symbols, LayoutView[] catalog, Action<Diagnostic>? report)
    {
        Path = file.Path;
        _text = file.Text;
        Symbols = symbols;
        Catalog = catalog;
        _report = report;
    }

    /// <summary>Gets the file's path.</summary>
    internal string Path { get; }

    /// <summary>Gets the known types.</summary>
    internal KnownSymbols Symbols { get; }

    /// <summary>Gets the views of every layout in the compilation.</summary>
    internal LayoutView[] Catalog { get; }

    /// <summary>Gets the names given to elements so far.</summary>
    internal HashSet<string> Names { get; } = [];

    /// <summary>Gets or sets the view model type, or <see langword="null"/> when the layout names none.</summary>
    internal INamedTypeSymbol? ViewModel { get; set; }

    /// <summary>Gets or sets the translation the layout's text goes through, as C# that names the method, or empty for none.</summary>
    internal string Translate { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether an error was found.</summary>
    internal bool Failed { get; private set; }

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
