// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes drawing a notice with <see cref="InfoBarPainter"/>, with any tone, any title and message, and any bounds, including an empty title.</summary>
public sealed class InfoBarDrawFuzzTests
{
    /// <summary>The longest title or message drawn.</summary>
    private const int LongestText = 12;

    /// <summary>Verifies that a notice is drawn without failing for any tone, text and room, with or without a close button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnyToneTextAndBounds_NeverFails()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, Gen.String[0, LongestText], Gen.String[0, LongestText], PainterInputs.Bounds, Gen.Bool).Sample(
            (tone, title, message, bounds, closable) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                InfoBarPainter.Draw(scope.Pass, TestLook.For(scope.Shapes), bounds, tone, title, message, closable);
                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
