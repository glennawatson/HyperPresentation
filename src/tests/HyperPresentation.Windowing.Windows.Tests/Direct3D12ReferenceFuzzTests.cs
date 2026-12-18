// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Direct3D12Native = HyperPresentation.Rendering.Direct3D12.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Counts the references left on the Direct3D 12 device after a backend is closed. Every object made from a device holds a
/// reference to it, so a queue, list, fence, heap or texture left alive shows here. Skips off Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12ReferenceFuzzTests
{
    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 16;

    /// <summary>The lowest feature level a device is asked for, 11.0.</summary>
    private const uint FeatureLevel = 0xB000;

    /// <summary>Verifies that closing a backend, whatever it drew, leaves its device with no more references than before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClosedBackend_LeavesNoReferenceToItsDevice()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide], Gen.Bool, Gen.Bool).Sample(
            (width, height, draws, closesInFrame) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // Direct3D 12 hands out one device per adapter, so what other tests still hold is counted first.
                var before = ReferencesLeft();
                using (var backend = new Direct3D12RenderBackend())
                {
                    backend.Resize(new(width, height));

                    // The tile is closed before its backend, which releases a closed tile's texture at its next frame or when closed.
                    var tile = backend.Surfaces.Create(1, 1);
                    if (draws)
                    {
                        Draw(backend, tile, closesInFrame);
                    }

                    tile.Dispose();
                }

                return ReferencesLeft() == before;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Draws one frame with a tile, which may be closed before the frame is shown.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="closesInFrame">Whether to close the tile before the frame is shown.</param>
    private static void Draw(Direct3D12RenderBackend backend, IRenderSurface tile, bool closesInFrame)
    {
        using var pass = backend.BeginFrame();
        var all = new LayoutRect(0, 0, backend.Size.Width, backend.Size.Height);
        pass.FillRect(all, uint.MaxValue);
        pass.DrawSurface(tile, all, false);
        if (closesInFrame)
        {
            tile.Dispose();
        }
    }

    /// <summary>Takes the adapter's one device again and lets go of it, which gives the references held by anyone else.</summary>
    /// <returns>The references left.</returns>
    /// <exception cref="InvalidOperationException">Direct3D 12 made no device.</exception>
    private static int ReferencesLeft()
    {
        var id = Guids.Device;
        HyperPresentation.Rendering.Direct3D12.Interop.HResult.Check(Direct3D12Native.CreateDevice(0, FeatureLevel, in id, out var device), "count the references");
        return Marshal.Release(device);
    }
}
