// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes how the Direct3D backends read what Windows answered, which needs no Direct3D, so it runs on every system.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DPiecesFuzzTests
{
    /// <summary>Verifies that any answer either passes or is refused with the failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAnswerFromDirect3D_PassesOrIsRefused()
    {
        var checkedCases = 0;
        var answer = Gen.OneOf(Gen.Const(0), Gen.Int);
        Gen.Select(answer, answer, Gen.Long).Sample(
            (made, waited, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var view = made >= 0;
                var kept = Passes(() => Direct3DRenderBackend.KeepTextureIfViewed(made, 0));
                var opened = handle == 0 ? !Passes(static () => _ = Direct3D12Device.FenceEvent(0)) : Direct3D12Device.FenceEvent((nint)handle) == (nint)handle;
                var finished = Direct3D12Device.WaitOrGiveUp((uint)waited, Direct3D12Device.Waited);
                return kept == view && opened && finished == (waited == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Determines whether an action is let through.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether it ran without the backends' failure.</returns>
    private static bool Passes(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
