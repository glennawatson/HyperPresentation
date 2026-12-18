// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>
/// Checks the promises of <see cref="IRenderSurface"/> on a surface held in memory: it hands a writer a target of its size and the state it was
/// given, keeps what the writer writes, and returns the writer's answer. The interface holds no code of its own, so the promises are checked on
/// an implementation.
/// </summary>
public sealed class IRenderSurfaceFuzzTests
{
    /// <summary>The largest side a surface is made at.</summary>
    private const int MostSide = 24;

    /// <summary>Fuzzes writing: the writer gets a target of the surface's size and the state given, what it writes is kept, and its answer is returned.</summary>
    [Test]
    [Category("Fuzz")]
    public void Write_AnyWriter_GetsTheSurfaceAndTheStateAndItsAnswerIsReturned() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte, Gen.Bool).Sample(
            static (width, height, value, answer) =>
            {
                using var surface = new MemorySurfaceFactory().Create(width, height);
                var written = surface.Write(
                    new Fill(value, answer),
                    static (target, in state) =>
                    {
                        target.Pixels.Fill(state.Value);
                        return state.Answer && target.Stride >= target.Width * MemorySurface.PixelBytes;
                    });
                var read = surface.Write(
                    value,
                    static (target, in state) => !target.Pixels.IsEmpty && target.Pixels[0] == state && target.Pixels[^1] == state);
                if (written != answer || !read || surface.Width != width || surface.Height != height)
                {
                    throw new InvalidOperationException("The writer's answer or its pixels were not kept.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>What a writer is asked to do.</summary>
    /// <param name="Value">The byte it fills the pixels with.</param>
    /// <param name="Answer">What it answers when the target is the size of the surface.</param>
    private readonly record struct Fill(byte Value, bool Answer);
}
