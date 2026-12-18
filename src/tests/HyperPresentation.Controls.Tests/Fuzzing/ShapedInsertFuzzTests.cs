// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the shaped insert against the plain shaping into a buffer, for sources that fit the stack and ones that need a rented buffer.</summary>
public sealed class ShapedInsertFuzzTests
{
    /// <summary>The most characters past the stack's length in a source.</summary>
    private const int Beyond = 60;

    /// <summary>The spare room in the buffer of the plain shaping.</summary>
    private const int Slack = 2;

    /// <summary>The largest limit of the rules.</summary>
    private const int MostLength = 40;

    /// <summary>Gets a source of letters and digits, spaces and line breaks, that is a little shorter or longer than the stack.</summary>
    private static Gen<string> Sources { get; } = Gen.String[Gen.Char["ab1 \né"], 0, ShapedInsert.StackLength + Beyond];

    /// <summary>Verifies the insert holds what the plain shaping into a buffer gives, with the same refusal, whether it used the stack or rented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_AnySource_MatchesPlainShaping()
    {
        var checkedCases = 0;
        Gen.Select(Sources, Gen.Int[0, MostLength], Gen.Enum<TextCharacterSet>(), Gen.Bool, Gen.Int[0, ShapedInsert.StackLength + Beyond]).Sample(
            (source, limit, set, lineBreaks, room) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var rules = new TextRules(limit, TextCasing.None, set, null);
                var plain = new char[source.Length + Slack];
                var kept = TextInputRules.Shape(rules, source, plain, lineBreaks, room, out var refused);
                using var shaped = ShapedInsert.Of(rules, source, lineBreaks, room, new char[ShapedInsert.StackLength]);
                return shaped.Text.SequenceEqual(plain.AsSpan(0, kept)) && shaped.Refusal == refused;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies missing rules are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_MissingRules_IsRefused() =>
        await Assert.That(static () => Shape(null!)).Throws<ArgumentNullException>();

    /// <summary>Shapes a short source with rules.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>How many characters were kept.</returns>
    private static int Shape(TextRules rules)
    {
        using var shaped = ShapedInsert.Of(rules, "a", false, 1, new char[ShapedInsert.StackLength]);
        return shaped.Text.Length;
    }
}
