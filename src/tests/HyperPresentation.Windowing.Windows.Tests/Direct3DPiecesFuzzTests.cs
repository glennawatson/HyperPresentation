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
                var kept = Passes(() => Direct3DRenderBackend.KeepTextureIfViewed(made, new(0, ownsHandle: false)));
                var opened = handle == 0 ? !Passes(static () => _ = Direct3D12Device.FenceEvent(0)) : Direct3D12Device.FenceEvent((nint)handle) == (nint)handle;
                var finished = Direct3D12Device.WaitOrGiveUp((uint)waited, Direct3D12Device.Waited);
                return kept == view && opened && finished == (waited == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the software adapter is tried only when the hardware one fails, and that the answer says whether either worked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAdapters_TryTheSoftwareOneSecond()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (hardware, software) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                List<bool> tried = [];
                var made = AdapterFallback.TryEither(
                    new Adapters(tried, hardware, software),
                    static (adapters, wantsSoftware) =>
                    {
                        adapters.Tried.Add(wantsSoftware);
                        return wantsSoftware ? adapters.Software : adapters.Hardware;
                    });
                return made == (hardware || software) && tried.SequenceEqual(hardware ? [false] : [false, true]);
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

    /// <summary>A stand-in for the two adapters.</summary>
    /// <param name="Tried">Receives whether each attempt asked for the software adapter.</param>
    /// <param name="Hardware">Whether the hardware adapter works.</param>
    /// <param name="Software">Whether the software adapter works.</param>
    private sealed record Adapters(List<bool> Tried, bool Hardware, bool Software);
}
