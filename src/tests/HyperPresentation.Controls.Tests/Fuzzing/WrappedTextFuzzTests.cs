// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="WrappedText"/> as the typesetter makes it from any text.</summary>
public sealed class WrappedTextFuzzTests
{
    /// <summary>The widest a text is wrapped to.</summary>
    private const double Widest = 200;

    /// <summary>Verifies that every line starts where the text says it does, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Wrap_AnyText_GivesEachLineItsStartInOrder()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Text, Gen.Double[0, Widest]).Sample(
            (given, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = given ?? string.Empty;
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                return Ordered(BlockTypesetter.Wrap(look, text, look.Body, width), text.Length);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether every line has a start in the text, in order, and the record compares by what it holds.</summary>
    /// <param name="wrapped">The wrapped text.</param>
    /// <param name="length">The length of the text.</param>
    /// <returns>Whether it does.</returns>
    private static bool Ordered(WrappedText wrapped, int length) =>
        wrapped.Lines.Length == wrapped.Starts.Length && wrapped.Starts.SequenceEqual(wrapped.Starts.Order())
        && Array.TrueForAll(wrapped.Starts, start => start >= 0 && start <= length) && wrapped == new WrappedText(wrapped.Lines, wrapped.Starts);
}
