// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>
/// Checks the promise of <see cref="IRenderSurfaceFactory"/> on a factory of surfaces held in memory: a surface has the size it was asked for.
/// The interface holds no code of its own, so the promise is checked on an implementation.
/// </summary>
public sealed class IRenderSurfaceFactoryFuzzTests
{
    /// <summary>The largest side a surface is made at.</summary>
    private const int MostSide = 24;

    /// <summary>Fuzzes the factory: a surface has the size asked for and reports the bytes its pixels take.</summary>
    [Test]
    [Category("Fuzz")]
    public void Create_AnySize_GivesASurfaceOfThatSize() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            static (width, height) =>
            {
                using var surface = Factory().Create(width, height);
                if (surface.Width != width || surface.Height != height || surface.ByteSize != (long)width * height * MemorySurface.PixelBytes)
                {
                    throw new InvalidOperationException("The surface is not the size it was made at.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes the factory the tests share.</summary>
    /// <returns>The factory.</returns>
    private static MemorySurfaceFactory Factory() => new();
}
