// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Makes and destroys Vulkan objects in any order and number: the pipeline parts, the device handle behind a context, the frame
/// pass and the frame layout changes.
/// </summary>
public sealed class VulkanLifetimeFuzzTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 32;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most calls on a pass.</summary>
    private const int MostCalls = 12;

    /// <summary>Verifies that every pipeline part is made and destroyed for either filter, any number of times.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPipelineParts_AreMadeAndDestroyed()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (linear, solid) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return MakeParts(context, linear ? VkEnums.FilterLinear : VkEnums.FilterNearest, solid);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a context's <see cref="VulkanDeviceHandle"/> can be closed any number of times.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberOfDisposals_CloseTheDeviceOnce()
    {
        if (VulkanContext.TryCreate() is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        var checkedCases = 0;
        Gen.Int[1, 3].Sample(
            times =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var context = VulkanContext.TryCreate()!;
                var open = !context.IsDisposed && !context.LogicalDevice.IsNull && !context.GraphicsQueue.IsNull;
                for (var i = 0; i < times; i++)
                {
                    context.Dispose();
                }

                return open && context.IsDisposed;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that any calls on a frame pass leave a frame that can be read, and that a last clear decides every pixel once the
    /// clip and opacity are reset.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPassCalls_EndWithTheLastClear()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        using var backend = new VulkanRenderBackend(context);
        var checkedCases = 0;
        Gen.Select(Gen.UInt.Array[0, MostCalls], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte, Gen.Bool).Sample(
            (calls, width, height, blue, stray) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                backend.Resize(new(width, height));
                using var tile = backend.Surfaces.Create(1, 1);
                var refused = !stray;
                using (var pass = (VulkanFramePass)backend.BeginFrame())
                {
                    foreach (var call in calls)
                    {
                        GeneratedPassCalls.Make(pass, tile, call);
                    }

                    if (stray)
                    {
                        refused = GeneratedPassCalls.RefusesForeignSurface(pass) && pass.Size.Width == width;
                    }

                    pass.SetOpacity(1);
                    pass.ClearClip();
                    pass.Clear(0xFF000000U | blue);
                }

                var pixels = new byte[width * height * BytesPerPixel];
                backend.ReadPixels(pixels);
                return refused && pixels[0] == blue && pixels[^BytesPerPixel] == blue && pixels[^1] == byte.MaxValue;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that reading a frame and going back to drawing keeps the two layout changes opposite.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReadOfAFrame_GoesBackToDrawing()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        using var frame = new VulkanFrameResources(context);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, 3]).Sample(
            (width, height, times) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                frame.Resize(width, height);
                if (!frame.Commands.Begin())
                {
                    return false;
                }

                for (var i = 0; i < times; i++)
                {
                    VulkanCommands.Barrier(frame.Commands.Buffer, frame.Target.Image.Handle, ReadTransitions.ToRead);
                    VulkanCommands.Barrier(frame.Commands.Buffer, frame.Target.Image.Handle, ReadTransitions.ToDraw);
                }

                return frame.Commands.SubmitAndWait() && ReadTransitions.ToRead.OldLayout == ReadTransitions.ToDraw.NewLayout
                    && ReadTransitions.ToRead.NewLayout == ReadTransitions.ToDraw.OldLayout;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that guards over nothing destroy nothing, and a device without a swapchain refuses to present.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNameAndTimeout_AreRefusedWhereNothingAnswers()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        Gen.Select(Gen.String.AlphaNumeric, Gen.ULong, Gen.Int[1, 3]).Sample(
            (name, timeout, times) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                for (var i = 0; i < times; i++)
                {
                    new OwnedBuffer(context, 0, 0).Dispose();
                    new OwnedImage(context, 0, 0).Dispose();
                    new OwnedCommandPool(context, 0).Dispose();
                }

                return RefusesToAcquire(timeout) && VulkanNative.ResolveLibrary($"not-{name}", typeof(VulkanContext).Assembly, null) == 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether device calls without a swapchain refuse to acquire.</summary>
    /// <param name="timeout">The wait.</param>
    /// <returns>Whether they refuse.</returns>
    private static bool RefusesToAcquire(ulong timeout)
    {
        try
        {
            _ = new VulkanDeviceCalls(default, false).AcquireNextImage(default, timeout, default, default, out _);
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return true;
        }
    }

    /// <summary>Makes each pipeline part, checks it and destroys what <see cref="VulkanPipelineParts"/> can destroy alone.</summary>
    /// <param name="context">The context.</param>
    /// <param name="filter">The sampler filter.</param>
    /// <param name="solid">Whether the pipeline fills with a solid colour.</param>
    /// <returns>Whether every part was made.</returns>
    private static bool MakeParts(VulkanContext context, uint filter, bool solid)
    {
        using var pipelines = new VulkanPipelines(context);
        var vertex = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.Vertex);
        var tile = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.TileFragment);
        var fill = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.SolidFragment);
        var pipeline = VulkanPipelineParts.CreatePipeline(context, vertex, solid ? fill : tile, pipelines.PipelineLayout, pipelines.RenderPass);
        var renderPass = VulkanPipelineParts.CreateRenderPass(context);
        var setLayout = VulkanPipelineParts.CreateSetLayout(context);
        var layout = VulkanPipelineParts.CreatePipelineLayout(context, setLayout);
        var pool = VulkanPipelineParts.CreateDescriptorPool(context);
        var sampler = VulkanPipelineParts.CreateSampler(context, filter);
        var made = vertex != 0 && tile != 0 && fill != 0 && pipeline != 0 && renderPass != 0 && setLayout != 0 && layout != 0 && pool != 0 && sampler != 0;
        VulkanPipelineParts.DestroyShaderModules(context, vertex, tile, fill);
        VulkanNative.DestroyPipeline(context.Device, pipeline);
        VulkanNative.DestroyRenderPass(context.Device, renderPass);
        VulkanNative.DestroyPipelineLayout(context.Device, layout);
        VulkanNative.DestroyDescriptorSetLayout(context.Device, setLayout);
        VulkanNative.DestroyDescriptorPool(context.Device, pool);
        VulkanNative.DestroySampler(context.Device, sampler);
        return made;
    }
}
