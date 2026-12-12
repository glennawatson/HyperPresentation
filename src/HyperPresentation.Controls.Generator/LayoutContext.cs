// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// What reading one layout needs and gathers: the types to check against, the file for locations, the other layouts' views, and
/// the problems found. It lives only while one layout is read; nothing of it leaves the read but plain values.
/// </summary>
[DebuggerDisplay("LayoutContext: {Path}")]
internal sealed class LayoutContext
{
    /// <summary>Initializes a new instance of the <see cref="LayoutContext"/> class.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    internal LayoutContext(LayoutFile file, KnownSymbols symbols, EquatableArray<LayoutView> catalog)
    {
        Path = file.Path;
        Source = SourceText.From(file.Text);
        Symbols = symbols;
        Catalog = catalog;
    }

    /// <summary>Gets the file's path.</summary>
    internal string Path { get; }

    /// <summary>Gets the file's text.</summary>
    internal SourceText Source { get; }

    /// <summary>Gets the known types.</summary>
    internal KnownSymbols Symbols { get; }

    /// <summary>Gets the views of every layout in the compilation.</summary>
    internal EquatableArray<LayoutView> Catalog { get; }

    /// <summary>Gets the problems found.</summary>
    internal List<DiagnosticInfo> Problems { get; } = [];

    /// <summary>Gets the names given to elements so far.</summary>
    internal HashSet<string> Names { get; } = [];

    /// <summary>Gets or sets the view model type, or <see langword="null"/> when the layout names none.</summary>
    internal INamedTypeSymbol? ViewModel { get; set; }

    /// <summary>Gets a value indicating whether an error was found.</summary>
    internal bool Failed
    {
        get
        {
            foreach (var problem in Problems)
            {
                if (problem.Severity == DiagnosticSeverity.Error)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Reports a problem at a place in the file.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="span">The place.</param>
    /// <param name="arguments">The message's arguments.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Report(DiagnosticDescriptor rule, TextSpan span, params object[] arguments)
    {
        var bounded = TextSpan.FromBounds(System.Math.Min(span.Start, Source.Length), System.Math.Min(span.End, Source.Length));
        Problems.Add(DiagnosticInfo.Of(rule, Path, bounded, Source.Lines.GetLinePositionSpan(bounded), arguments));
    }
}
