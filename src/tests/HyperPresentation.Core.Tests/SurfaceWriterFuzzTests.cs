// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that a writer of surfaces is called with the target and the state it is given, and that what it answers is what the call gives.</summary>
public sealed class SurfaceWriterFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The widest target generated.</summary>
    private const int MostWidth = 16;

    /// <summary>Fuzzes the call: any writer gets the target and the state exactly as given and its answer is the call's.</summary>
    [Test]
    [Category("Fuzz")]
    public void Invoke_AnyTargetAndState_PassesThemThroughAndReturnsTheAnswer() =>
        Gen.Select(Gen.Int[1, MostWidth], Gen.Int[1, MostWidth], Gen.Int, Gen.Bool).Sample(
            static (width, height, number, answer) =>
            {
                var pixels = new byte[width * height * PixelBytes];
                var target = new RenderTarget(pixels, width, height, width * PixelBytes);
                var seen = false;
                SurfaceWriter<Request> writer = (given, in state) =>
                {
                    seen = given.Width == width && given.Height == height && given.Stride == width * PixelBytes && given.Pixels.Length == pixels.Length && state.Number == number;
                    return state.Answer;
                };

                var result = writer(target, new(number, answer));

                if (!seen || result != answer)
                {
                    throw new InvalidOperationException("The writer was not called with what it was given, or its answer was not returned.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>What a writer is called with besides the target.</summary>
    /// <param name="Number">A number the writer checks.</param>
    /// <param name="Answer">What the writer answers.</param>
    private readonly record struct Request(int Number, bool Answer);
}
