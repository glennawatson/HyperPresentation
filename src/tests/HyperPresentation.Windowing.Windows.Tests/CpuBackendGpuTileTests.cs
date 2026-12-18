// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Windowing.Windows.Tests;

/// <summary>Verifies an app's surface factory of a GPU backend still works when the CPU backend takes its place.</summary>
[SupportedOSPlatform("windows")]
public sealed class CpuBackendGpuTileTests
{
    /// <summary>The width and height of the frames and tiles.</summary>
    private const int Side = 2;

    /// <summary>Verifies the CPU backend draws the tiles of each GPU backend's factory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CpuBackend_DrawsTheTilesOfEveryGpuFactory()
    {
        IRenderSurfaceFactory[] factories =
        [
            new Direct3DSurfaceFactory(new()),
            new Direct3D12SurfaceFactory(new()),
        ];
        var drawn = new List<uint>();
        uint[] shown = [];
        using var cpu = new CpuRenderBackend((pixels, _, _) => shown = [BitConverter.ToUInt32(pixels)]);
        cpu.Resize(new(Side, Side));
        foreach (var factory in factories)
        {
            using var tile = factory.Create(Side, Side);
            _ = tile.Write(byte.MaxValue, static (target, in value) =>
            {
                target.Pixels.Fill(value);
                return true;
            });
            using (var pass = cpu.BeginFrame())
            {
                pass.Clear(0);
                pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
            }

            drawn.AddRange(shown);
        }

        await Assert.That(drawn.Count).IsEqualTo(factories.Length);
        await Assert.That(drawn.TrueForAll(static pixel => pixel == uint.MaxValue)).IsTrue();
    }
}
