// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives drawn runs any size, with a surface and without one.</summary>
public sealed class TextRunFuzzTests
{
    /// <summary>Verifies a run keeps the very surface it was made with and its size, and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySurfaceAndSize_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var surface = backend.Surfaces.Create(1, 1);
        Gen.Select(Gen.Bool, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (drawn, width, height) =>
            {
                _ = cases.Add();
                var held = drawn ? surface : null;
                var run = new TextRun(held, width, height);
                var copy = new TextRun(held, width, height);
                var (deconstructedSurface, deconstructedWidth, deconstructedHeight) = run;
                return ReferenceEquals(run.Surface, held) && run.Width == width && run.Height == height
                    && ReferenceEquals(deconstructedSurface, held) && deconstructedWidth == width && deconstructedHeight == height
                    && run == copy && run.GetHashCode() == copy.GetHashCode()
                    && run != run with { Width = width + 1 } && run != run with { Height = height + 1 }
                    && run != run with { Surface = drawn ? null : surface };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
