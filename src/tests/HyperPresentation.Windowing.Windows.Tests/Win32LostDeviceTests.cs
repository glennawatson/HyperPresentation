// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Verifies that a Windows window whose device is removed starts a new one, and that tiles follow their backend.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32LostDeviceTests
{
    /// <summary>The DXGI result of a removed device.</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>The width and height of the frames and tiles.</summary>
    private const int Side = 4;

    /// <summary>Verifies a window that loses its Direct3D device gets one of the same kind and asks to be drawn.</summary>
    /// <param name="preference">The backend asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Gpu)]
    [Arguments(RenderBackendPreference.Direct3D12)]
    public async Task Window_ReplacesARemovedDevice(RenderBackendPreference preference)
    {
        using var window = new Win32Window(preference, new RecordingAccessibilityBridge());
        var first = window.Backend;
        Skip.Unless(first.Kind != RenderBackendKind.Cpu, "This machine has no Direct3D device.");
        using var tile = Filled(first.Surfaces);
        Draw(first, tile);
        var asked = 0;
        using var following = window.Events.SubscribeSafe(
            found => asked += found.Kind == WindowEventKind.Exposed && window.Backend != first ? 1 : 0,
            static _ => { });

        Remove(first);
        var dead = !first.IsAlive;
        window.PumpEvents(0);
        Draw(window.Backend, tile);

        await Assert.That(dead).IsTrue();
        await Assert.That(window.Backend).IsNotSameReferenceAs(first);
        await Assert.That(window.Backend.Kind).IsEqualTo(first.Kind);
        await Assert.That(window.Backend.IsAlive).IsTrue();
        await Assert.That(asked).IsGreaterThan(0);
    }

    /// <summary>Verifies a window replaces a dead CPU backend, and pumping a closed window makes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_ReplacesADeadCpuBackend()
    {
        IRenderBackend first;
        IRenderBackend second;
        using (var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()))
        {
            first = window.Backend;
            first.Dispose();
            window.PumpEvents(0);
            second = window.Backend;
        }

        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Kind).IsEqualTo(RenderBackendKind.Cpu);
        await Assert.That(second.IsAlive).IsFalse();
    }

    /// <summary>Verifies a lost backend's kind is asked for first when it is not the one the choice tries first.</summary>
    /// <param name="lost">The kind of the lost backend.</param>
    /// <param name="expected">What is asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendKind.Direct3D11, RenderBackendPreference.Gpu)]
    [Arguments(RenderBackendKind.Direct3D12, RenderBackendPreference.Direct3D12)]
    [Arguments(RenderBackendKind.Vulkan, RenderBackendPreference.Vulkan)]
    public async Task PreferenceFor_AsksForTheLostKind(RenderBackendKind lost, RenderBackendPreference expected) =>
        await Assert.That(Win32GpuBackends.PreferenceFor(lost, RenderBackendPreference.Gpu)).IsEqualTo(expected);

    /// <summary>Verifies a tile drawn by one Direct3D 11 device draws on another, also once the first is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D11Tile_DrawsOnAnotherDevice()
    {
        var first = new Direct3DRenderBackend();
        using var second = new Direct3DRenderBackend();
        first.Resize(new(Side, Side));
        second.Resize(new(Side, Side));
        using var tile = (Direct3DTileSurface)Filled(first.Surfaces);
        Draw(first, tile);
        var firstTexture = tile.Texture;

        Draw(second, tile);
        var secondTexture = tile.Texture;
        first.Dispose();
        Draw(second, tile);
        var pixels = new byte[Side * Side * sizeof(uint)];
        second.ReadPixels(pixels);

        await Assert.That(secondTexture).IsNotSameReferenceAs(firstTexture);
        await Assert.That(pixels.AsSpan().ContainsAnyExcept(byte.MaxValue)).IsFalse();
    }

    /// <summary>Verifies the same on Direct3D 12.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D12Tile_DrawsOnAnotherDevice()
    {
        var first = new Direct3D12RenderBackend();
        using var second = new Direct3D12RenderBackend();
        first.Resize(new(Side, Side));
        second.Resize(new(Side, Side));
        using var tile = (Direct3D12TileSurface)Filled(first.Surfaces);
        Draw(first, tile);
        var firstTexture = tile.Texture;

        Draw(second, tile);
        var secondTexture = tile.Texture;
        first.Dispose();
        Draw(second, tile);
        var pixels = new byte[Side * Side * sizeof(uint)];
        second.ReadPixels(pixels);

        await Assert.That(secondTexture).IsNotSameReferenceAs(firstTexture);
        await Assert.That(pixels.AsSpan().ContainsAnyExcept(byte.MaxValue)).IsFalse();
    }

    /// <summary>Makes a backend's device report that it was removed.</summary>
    /// <param name="backend">The Direct3D backend.</param>
    private static void Remove(IRenderBackend backend)
    {
        if (backend is Direct3DRenderBackend eleven)
        {
            eleven.Device.Shown(DeviceRemoved);
            return;
        }

        ((Direct3D12RenderBackend)backend).Device.Shown(DeviceRemoved);
    }

    /// <summary>Makes a white tile.</summary>
    /// <param name="factory">What makes it.</param>
    /// <returns>The tile.</returns>
    private static IRenderSurface Filled(IRenderSurfaceFactory factory)
    {
        var tile = factory.Create(Side, Side);
        _ = tile.Write(byte.MaxValue, static (target, in value) =>
        {
            target.Pixels.Fill(value);
            return true;
        });
        return tile;
    }

    /// <summary>Draws a tile over a backend's frame.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    private static void Draw(IRenderBackend backend, IRenderSurface tile)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(0);
        pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
    }
}
