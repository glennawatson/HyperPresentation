// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal;
using MetalNative = HyperPresentation.Rendering.Metal.Interop.NativeMethods;
using MetalSelectors = HyperPresentation.Rendering.Metal.Interop.Selectors;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the Metal device handles shaders Metal refuses and a frame with nothing to draw into. These need a Mac with a GPU.</summary>
[SupportedOSPlatform("macos")]
public sealed class MetalDeviceTests
{
    /// <summary>The reason the tests skip off macOS.</summary>
    private const string MacOnly = "Metal only runs on macOS.";

    /// <summary>The reason the tests skip on a Mac with no GPU Metal can use.</summary>
    private const string NoGpu = "This Mac has no GPU Metal can use.";

    /// <summary>Gets shader text Metal cannot compile.</summary>
    private static ReadOnlySpan<byte> BrokenShaders => "this is not Metal\0"u8;

    /// <summary>
    /// A pipeline Metal refused is reported. Shaders without the pipeline's functions would reach this through Metal, but Metal's
    /// validation stops the process on a pipeline with no vertex function instead of refusing it, so the refusal is handed over here.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RefusedPipelineIsReported()
    {
        const nint Pipeline = 0x40;

        await Assert.That(MetalDevice.Made(Pipeline)).IsEqualTo(Pipeline);
        await Assert.That(static () => MetalDevice.Made(0)).Throws<InvalidOperationException>();
    }

    /// <summary>Shaders Metal cannot compile are refused.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RefusedShadersAreReported()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(MacOnly);
            return;
        }

        var device = MetalNative.CreateSystemDefaultDevice();
        if (device == 0)
        {
            Skip.Test(NoGpu);
            return;
        }

        try
        {
            await Assert.That(() => MetalDevice.CreatePipeline(device, BrokenShaders)).Throws<InvalidOperationException>();
        }
        finally
        {
            MetalNative.SendVoid(device, MetalSelectors.Release);
        }
    }

    /// <summary>A device with no layer that was never given a size has nothing to draw into, so a frame draws nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FrameBeforeASizeDrawsNothing()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(MacOnly);
            return;
        }

        MetalDevice device;
        try
        {
            device = MetalDevice.Create(0);
        }
        catch (InvalidOperationException)
        {
            Skip.Test(NoGpu);
            return;
        }

        using (device)
        {
            device.DrawFrame(new());

            await Assert.That(device.Width).IsEqualTo(0);
        }
    }
}
