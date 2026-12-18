// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that a move keeps the range and the count it is given, is equal exactly when both are, and agrees with what a text move gives.</summary>
public sealed class TextMoveFuzzTests
{
    /// <summary>Gets spans of any ends, in order or not.</summary>
    private static Gen<TextSpan> Spans { get; } = Gen.Select(FuzzValues.Int, FuzzValues.Int, static (start, end) => new TextSpan(start, end));

    /// <summary>Fuzzes construction: the move holds the range and count given, and deconstructs to them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyRangeAndCount_AreKeptAndDeconstructed() =>
        Gen.Select(Spans, FuzzValues.Int).Sample(
            static (range, moved) =>
            {
                var move = new TextMove(range, moved);
                var (deconstructedRange, deconstructedMoved) = move;
                if (move.Range != range || move.Moved != moved || deconstructedRange != range || deconstructedMoved != moved)
                {
                    throw new InvalidOperationException("The move changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two moves are equal exactly when the range and the count are, and equal moves have the same hash and text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoMoves_AreEqualExactlyWhenRangeAndCountAre() =>
        Gen.Select(Spans, FuzzValues.Int, Spans, FuzzValues.Int, Gen.Int[0, 1]).Sample(
            static (range, moved, otherRange, otherMoved, same) =>
            {
                var first = new TextMove(range, moved);
                var second = same == 1 ? new TextMove(range, moved) : new TextMove(otherRange, otherMoved);
                var expected = range == second.Range && moved == second.Moved;
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || first.Equals((object)second) != expected
                    || (expected && (first.GetHashCode() != second.GetHashCode() || first.ToString() != second.ToString())) || first.Equals(null))
                {
                    throw new InvalidOperationException("Equality does not follow the range and the count.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the moves the text ranges give: a move never reports more steps than were asked for, and keeps its range inside the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Move_AnyTextRangeAndCount_GivesAMoveInsideTheText() =>
        Gen.Select(FuzzValues.Text, Spans, Gen.Enum<TextRangeUnit>(), FuzzValues.Int).Sample(
            static (text, range, unit, count) =>
            {
                var content = text ?? string.Empty;
                var move = TextRanges.Move(content.AsSpan(), range, unit, count);
                if (move.Range.Start < 0 || move.Range.End < move.Range.Start || move.Range.End > content.Length || Math.Abs((long)move.Moved) > Math.Abs((long)count))
                {
                    throw new InvalidOperationException($"{unit} moved {move.Moved} for {count} and gave {move.Range} in {content.Length} characters.");
                }
            },
            iter: FuzzCounts.Iterations);
}
