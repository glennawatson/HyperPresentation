// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>What reading one layout needs and gathers: the types to check against, the file for locations, and the problems found.</summary>
[DebuggerDisplay("LayoutContext: {Path}")]
internal sealed class LayoutContext
{
    /// <summary>Initializes a new instance of the <see cref="LayoutContext"/> class.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types.</param>
    internal LayoutContext(LayoutFile file, KnownSymbols symbols)
    {
        Path = file.Path;
        Source = SourceText.From(file.Text);
        Symbols = symbols;
    }

    /// <summary>Gets the file's path.</summary>
    internal string Path { get; }

    /// <summary>Gets the file's text.</summary>
    internal SourceText Source { get; }

    /// <summary>Gets the known types.</summary>
    internal KnownSymbols Symbols { get; }

    /// <summary>Gets the problems found.</summary>
    internal List<Diagnostic> Problems { get; } = [];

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
    internal void Report(DiagnosticDescriptor rule, TextSpan span, params object[] arguments) =>
        Problems.Add(Diagnostic.Create(rule, LocationOf(span), arguments));

    /// <summary>Gets the location of a place in the file.</summary>
    /// <param name="span">The place.</param>
    /// <returns>The location.</returns>
    internal Location LocationOf(TextSpan span)
    {
        var bounded = TextSpan.FromBounds(System.Math.Min(span.Start, Source.Length), System.Math.Min(span.End, Source.Length));
        return Location.Create(Path, bounded, Source.Lines.GetLinePositionSpan(bounded));
    }
}
