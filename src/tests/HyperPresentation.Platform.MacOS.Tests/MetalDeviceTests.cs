// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>How the Metal device handles a missing GPU, shaders Metal refuses, a frame with nothing to draw into, and clear colours.</summary>
public sealed class MetalDeviceTests
{
    /// <summary>The reason the tests skip on a Mac with no GPU Metal can use.</summary>
    private const string NoGpu = "This Mac has no GPU Metal can use.";

    /// <summary>A missing GPU and a pipeline Metal refused are both reported.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MissingGpuAndRefusedPipelineAreReported()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => MetalDevice.Create(ObjectiveCObject.None, null)).Throws<InvalidOperationException>();
            await Assert.That(static () => MetalDevice.Made(null)).Throws<InvalidOperationException>();
            await Assert.That(static () => MetalDevice.MadeLayer(null)).Throws<InvalidOperationException>();
        }
    }

    /// <summary>Shaders Metal cannot compile are refused, and the compositor's own shaders make a pipeline.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ShadersAreCompiledOrRefused()
    {
        var holds = new ObjectiveCRuntimeHolds();
        if (MetalObjects.CreateSystemDefaultDevice(holds) is not { } device)
        {
            Skip.Test(NoGpu);
            return;
        }

        using (device)
        {
            using var pipeline = MetalDevice.CreatePipeline(holds, device.Object, MetalShaderSource.Text);

            await Assert.That(() => MetalDevice.CreatePipeline(holds, device.Object, "this is not Metal")).Throws<InvalidOperationException>();
            await Assert.That(MetalDevice.Made(pipeline)).IsSameReferenceAs(pipeline);
        }
    }

    /// <summary>A device with no layer that was never given a size has nothing to draw into, so a frame draws nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FrameBeforeASizeDrawsNothing()
    {
        MetalDevice device;
        try
        {
            device = MetalDevice.Create(ObjectiveCObject.None);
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

    /// <summary>A clear colour reaches Metal premultiplied, with each channel from 0 to 1 in red, green, blue, alpha order.</summary>
    /// <param name="argb">The colour in 0xAARRGGBB.</param>
    /// <param name="red">The premultiplied red byte.</param>
    /// <param name="green">The premultiplied green byte.</param>
    /// <param name="blue">The premultiplied blue byte.</param>
    /// <param name="alpha">The alpha byte.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0xFF336699U, 0x33, 0x66, 0x99, 0xFF)]
    [Arguments(0x80FF0000U, 0x80, 0x00, 0x00, 0x80)]
    [Arguments(0x00FFFFFFU, 0x00, 0x00, 0x00, 0x00)]
    public async Task ClearColorIsPremultipliedAndScaled(uint argb, int red, int green, int blue, int alpha)
    {
        const double ChannelMax = byte.MaxValue;
        var color = MetalDevice.ClearColorOf(argb);

        using (Assert.Multiple())
        {
            await Assert.That(color.Red).IsEqualTo(red / ChannelMax);
            await Assert.That(color.Green).IsEqualTo(green / ChannelMax);
            await Assert.That(color.Blue).IsEqualTo(blue / ChannelMax);
            await Assert.That(color.Alpha).IsEqualTo(alpha / ChannelMax);
        }
    }
}
