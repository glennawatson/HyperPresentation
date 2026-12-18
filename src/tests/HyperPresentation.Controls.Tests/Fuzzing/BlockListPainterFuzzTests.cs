// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockListPainter.Paint"/> with any bounds, scroll position and current block.</summary>
public sealed class BlockListPainterFuzzTests
{
    /// <summary>The most blocks a list has.</summary>
    private const int MostBlocks = 40;

    /// <summary>The most blocks in a group.</summary>
    private const int MostGroup = 5;

    /// <summary>The farthest a number reaches.</summary>
    private const int Reach = 200;

    /// <summary>The widest a list is painted.</summary>
    private const int Widest = 260;

    /// <summary>Verifies that painting never fails, asks for no new frame, keeps the column inside the bounds and shows only blocks of the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paint_AnyBoundsAndPlace_KeepsTheColumnInside()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[1, MostGroup], Gen.Int[0, Widest], Gen.Int[0, Widest], Gen.Int[-Reach, Reach], Gen.Bool).Sample(
            (count, group, width, height, place, keyboard) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new BlockListFixture(count, group);
                fixture.List.ScrollToItem(place);
                fixture.List.Current = place;
                fixture.Settle();
                using var frame = new CpuFrame(Widest, Widest);
                var bounds = new LayoutRect(0, 0, width, height);
                var canvas = new CanvasFrame(bounds, bounds, TestLook.For(frame.Shapes), place, keyboard);
                bool again;
                using (var pass = frame.Backend.BeginFrame())
                {
                    again = Painted(fixture.Content, pass, canvas);
                }

                var content = fixture.Content;
                return !again && content.ColumnWidth >= 0 && content.ColumnWidth <= width && content.ColumnX >= bounds.X && content.LastShown < Math.Max(1, content.Store.Count);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Paints a list both ways, through the painter and through the content.</summary>
    /// <param name="content">The list.</param>
    /// <param name="pass">The pass.</param>
    /// <param name="canvas">The frame.</param>
    /// <returns>Whether either asked for another frame.</returns>
    private static bool Painted(BlockListContent content, IFramePass pass, in CanvasFrame canvas) =>
        BlockListPainter.Paint(content, pass, canvas) || content.Paint(pass, canvas);
}
