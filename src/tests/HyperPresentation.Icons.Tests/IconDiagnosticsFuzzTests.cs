// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Microsoft.CodeAnalysis;
using Diagnostics = EndPointGenerator::HyperPresentation.Icons.Generator.IconDiagnostics;
using Problem = EndPointGenerator::HyperPresentation.Icons.Generator.DiagnosticInfo;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a problem becomes an error of the build at exactly its place, for any id, message and place a scan can make.</summary>
public sealed class IconDiagnosticsFuzzTests
{
    /// <summary>The largest number a place is made of.</summary>
    private const int MostNumber = 10_000;

    /// <summary>Gets the numbers of a place: where it starts and how long it is, and the line and column it starts at and how far it goes on.</summary>
    private static Gen<Extent> Extents { get; } = Gen.Select(
        Gen.Int[0, MostNumber],
        Gen.Int[0, MostNumber],
        Gen.Int[0, MostNumber],
        Gen.Int[0, MostNumber],
        Gen.Int[0, MostNumber],
        Gen.Int[0, MostNumber],
        static (start, length, line, column, extraLines, extraColumns) => new Extent(start, length, line, column, extraLines, extraColumns));

    /// <summary>Fuzzes the error: for any problem it is an error with the problem's id and message at the problem's path, offsets and lines.</summary>
    [Test]
    [Category("Fuzz")]
    public void Create_AnyProblem_IsAnErrorAtItsPlace() =>
        Gen.Select(Gen.String, Gen.String, Gen.String, Extents).Sample(
            static (id, message, path, extent) =>
            {
                var (start, length, line, column, extraLines, extraColumns) = extent;
                var endLine = line + extraLines;
                var endColumn = extraLines == 0 ? column + extraColumns : extraColumns;
                var problem = new Problem($"HPI{id}", message, new Spot(path, start, length, line, column, endLine, endColumn));

                var error = Diagnostics.Create(problem);

                var span = error.Location.GetLineSpan();
                if (error.Id != problem.Id || error.Severity != DiagnosticSeverity.Error || error.GetMessage() != message || error.Location.SourceSpan.Start != start
                    || error.Location.SourceSpan.Length != length || span.StartLinePosition.Line != line || span.StartLinePosition.Character != column
                    || span.EndLinePosition.Line != endLine || span.EndLinePosition.Character != endColumn || span.Path != path)
                {
                    throw new InvalidOperationException("The error is not at the place of the problem.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>The numbers of a place the fuzzer chose.</summary>
    /// <param name="Start">Where the place starts in the text.</param>
    /// <param name="Length">How long the place is.</param>
    /// <param name="Line">The line it starts on.</param>
    /// <param name="Column">The column it starts at.</param>
    /// <param name="ExtraLines">How many lines further it ends.</param>
    /// <param name="ExtraColumns">How many columns further it ends, from the start column when on the same line.</param>
    private sealed record Extent(int Start, int Length, int Line, int Column, int ExtraLines, int ExtraColumns);
}
