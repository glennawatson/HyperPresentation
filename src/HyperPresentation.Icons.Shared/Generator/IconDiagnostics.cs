// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Icons.Generator;

/// <summary>Turns the problems a plan holds as plain values into compiler errors at their place in the layout.</summary>
public static class IconDiagnostics
{
    /// <summary>The category of every icon problem.</summary>
    private const string Category = "HyperPresentation.Icons";

    /// <summary>Makes the error of a problem.</summary>
    /// <param name="problem">The problem.</param>
    /// <returns>The error, which fails the build.</returns>
    public static Diagnostic Create(DiagnosticInfo problem)
    {
        var descriptor = new DiagnosticDescriptor(problem.Id, "An icon is not baked", "{0}", Category, DiagnosticSeverity.Error, true);
        var place = problem.Where;
        var span = new LinePositionSpan(new(place.Line, place.Column), new(place.EndLine, place.EndColumn));
        return Diagnostic.Create(descriptor, Location.Create(place.Path, new(place.Start, place.Length), span), problem.Message);
    }
}
