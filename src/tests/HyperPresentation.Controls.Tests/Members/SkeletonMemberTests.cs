// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a skeleton keeps its line count from one to twenty.</summary>
public sealed class SkeletonMemberTests
{
    /// <summary>The most lines a skeleton shows.</summary>
    private const int MostLines = 20;

    /// <summary>The lines a new skeleton shows.</summary>
    private const int DefaultLines = 3;

    /// <summary>Verifies that a new skeleton shows three lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_ShowsThreeLines()
    {
        using var skeleton = new Skeleton();

        await Assert.That(skeleton.Lines).IsEqualTo(DefaultLines);
    }

    /// <summary>Verifies that the number of lines is held from one to twenty.</summary>
    /// <param name="asked">The number asked for.</param>
    /// <param name="expected">The number kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, 1)]
    [Arguments(0, 1)]
    [Arguments(DefaultLines, DefaultLines)]
    [Arguments(MostLines, MostLines)]
    [Arguments(MostLines + 1, MostLines)]
    [Arguments(int.MaxValue, MostLines)]
    public async Task Lines_AreHeldFromOneToTwenty(int asked, int expected)
    {
        using var skeleton = new Skeleton { Lines = asked };

        await Assert.That(skeleton.Lines).IsEqualTo(expected);
    }

    /// <summary>Verifies that any number of lines is held from one to twenty and any shape and text are kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLinesShapeAndText_AreKept()
    {
        var cases = 0;
        Gen.Select(PropertyValues.Int, Gen.Enum<SkeletonShape>(), FuzzInputs.Text).Sample(
            (lines, shape, text) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var skeleton = new Skeleton { Lines = lines, Shape = shape, Text = text! };
                return skeleton.Lines == Math.Clamp(lines, 1, MostLines) && skeleton.Shape == shape && skeleton.Text == (text ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the line count alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheLineCountAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Skeleton { Lines = DefaultLines + 1 },
            static skeleton => skeleton.Lines == DefaultLines + 1)).IsTrue();
}
