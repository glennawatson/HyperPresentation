// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Draws runs frame by frame, in any amounts and with any labels repeated from earlier frames, and checks the surface of a run a frame
/// placed is never disposed before that frame ends, and that every run is disposed exactly once by the end.
/// </summary>
public sealed class TextRunsTrimFuzzTests
{
    /// <summary>The number of cases to run: each draws up to thousands of runs.</summary>
    private const int Cases = 50;

    /// <summary>The most frames one case draws.</summary>
    private const int MostFrames = 6;

    /// <summary>The most distinct labels one case draws from, more than a run cache keeps.</summary>
    private const int MostLabels = 1_200;

    /// <summary>The most labels one frame places, with enough frames over the capacity of a run cache to make it trim.</summary>
    private const int MostPerFrame = 900;

    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The text size in pixels.</summary>
    private const int Size = 12;

    /// <summary>Gets the labels of each frame, as numbers that repeat across frames.</summary>
    private static Gen<int[][]> Frames { get; } =
        Gen.Int[0, MostLabels - 1].Array[0, MostPerFrame].Array[1, MostFrames];

    /// <summary>Verifies that no surface placed in a frame is disposed by the trim that ends the frame, and that disposing releases every one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Trim_NeverDisposesARunTheEndedFrameUsed()
    {
        var cases = 0;
        Frames.Sample(
            frames =>
            {
                _ = Interlocked.Increment(ref cases);
                return Run(frames);
            },
            iter: Cases,
            threads: 1);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Draws the frames and checks the surfaces.</summary>
    /// <param name="frames">The labels each frame places.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool Run(int[][] frames)
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        var surfaces = new DisposalTrackingSurfaces(backend.Surfaces);
        var runs = new TextRuns(surfaces);
        var style = new TextStyle(Size, TextWeight.Normal);
        var made = new HashSet<DisposalTrackingSurfaces.Tracked>();
        foreach (var frame in frames)
        {
            var placed = new List<DisposalTrackingSurfaces.Tracked>(frame.Length);
            foreach (var label in frame)
            {
                var surface = (DisposalTrackingSurfaces.Tracked)runs.Get(label.ToString(CultureInfo.InvariantCulture), style, Black).Surface!;
                _ = made.Add(surface);
                placed.Add(surface);
            }

            _ = runs.Trim();
            if (placed.Exists(static surface => surface.IsDisposed))
            {
                return false;
            }
        }

        runs.Dispose();
        return made.All(static surface => surface.IsDisposed) && surfaces.Disposed == made.Count;
    }
}
