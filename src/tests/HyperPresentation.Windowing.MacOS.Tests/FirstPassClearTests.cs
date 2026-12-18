// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the first pass of a Metal frame picks its start. It needs no Mac, so it runs everywhere.</summary>
public sealed class FirstPassClearTests
{
    /// <summary>The colour a test frame asks to clear to.</summary>
    private const uint Opaque = 0xFF112233;

    /// <summary>Verifies that a frame that asks for a clear gets it on a drawable and on a plain texture.</summary>
    /// <param name="drawable">Whether the target is a drawable.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Of_FrameClear_IsKept(bool drawable) =>
        await Assert.That(FirstPassClear.Of(drawable, Opaque)).IsEqualTo(Opaque);

    /// <summary>Verifies that a drawable with no clear asked for starts from transparent, not from a stale image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_DrawableWithNoClear_ClearsToTransparent() =>
        await Assert.That(FirstPassClear.Of(targetIsDrawable: true, frameClear: null)).IsEqualTo(FirstPassClear.Transparent);

    /// <summary>Verifies that a plain texture with no clear asked for keeps what it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_PlainTextureWithNoClear_KeepsTheContents() =>
        await Assert.That(FirstPassClear.Of(targetIsDrawable: false, frameClear: null)).IsNull();

    /// <summary>Verifies that for any inputs the answer is the frame's clear when there is one, else transparent for a drawable, else none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_AnyInputs_FollowsTheRule()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.UInt).Sample(
            (drawable, has, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                uint? frame = has ? color : null;
                uint? fallback = drawable ? FirstPassClear.Transparent : null;
                return FirstPassClear.Of(drawable, frame) == (frame ?? fallback);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
