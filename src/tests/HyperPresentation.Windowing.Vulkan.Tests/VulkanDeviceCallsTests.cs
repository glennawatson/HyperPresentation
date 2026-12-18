// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the typed device commands against a real driver. The tests skip on machines with no Vulkan driver.</summary>
public sealed class VulkanDeviceCallsTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The width of the viewport and scissor the first test records.</summary>
    private const int Width = 64;

    /// <summary>The height of the viewport and scissor the first test records.</summary>
    private const int Height = 32;

    /// <summary>The largest side of a viewport or scissor the fuzz tests record.</summary>
    private const int MostSide = 4096;

    /// <summary>The most commands the fuzz tests record in one buffer.</summary>
    private const int MostCommands = 32;

    /// <summary>The size of the structures the tests write.</summary>
    private const int StructSize = 96;

    /// <summary>The VkResult of a wait that timed out.</summary>
    private const int Timeout = 2;

    /// <summary>The depth range end of a viewport.</summary>
    private const float MaxDepth = 1F;

    /// <summary>Verifies the context's calls belong to its device and queue, which are not the null handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_GivesCallsForItsDevice()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            await Assert.That(context.Calls.Device).IsEqualTo(context.LogicalDevice);
            await Assert.That(context.LogicalDevice.IsNull).IsFalse();
            await Assert.That(context.GraphicsQueue.IsNull).IsFalse();
        }
    }

    /// <summary>Verifies a viewport, a scissor and a barrier recorded through the typed commands are accepted and finish on the GPU.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypedCommands_AreRecordedAndFinish()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        bool began;
        bool finished;
        using (context)
        {
            using var commands = new VulkanFrameCommands(context);
            began = commands.Begin();
            RecordViewportAndScissor(commands.Buffer, Width, Height);
            finished = commands.SubmitAndWait();
        }

        await Assert.That(began).IsTrue();
        await Assert.That(finished).IsTrue();
    }

    /// <summary>Verifies any viewport and scissor sizes recorded in any number are accepted and finish on the GPU.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyViewportsAndScissors_AreRecordedAndFinish()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, MostCommands]).Sample(
            (width, height, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var context = VulkanContext.TryCreate()!;
                using var commands = new VulkanFrameCommands(context);
                if (!commands.Begin())
                {
                    return false;
                }

                for (var i = 0; i < count; i++)
                {
                    RecordViewportAndScissor(commands.Buffer, width, height);
                }

                return commands.SubmitAndWait();
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a fence that nothing signals times out when waited on, and can be reset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fence_NothingSignals_TimesOutAndResets()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            Span<byte> info = stackalloc byte[StructSize];
            var writer = new VkWriter(info);
            writer.U32(VkEnums.FenceCreateInfoType);
            writer.Pointer(0);
            writer.U32(0);
            await Assert.That(VulkanNative.CreateFence(context.Device, info, out var made)).IsEqualTo(VkConstants.Success);
            var fence = new VkFence(made);

            var waited = context.Calls.WaitForFence(fence, 0);
            var reset = context.Calls.ResetFence(fence);
            VulkanNative.DestroyFence(context.Device, made);

            await Assert.That(waited).IsEqualTo(Timeout);
            await Assert.That(reset).IsEqualTo(VkConstants.Success);
        }
    }

    /// <summary>Verifies a device made without the swapchain extension refuses the swapchain commands, which the loader could not dispatch.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutSwapchain_RefusesTheSwapchainCommands()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            var calls = new VulkanDeviceCalls(context.LogicalDevice, hasSwapchain: false);

            await Assert.That(calls.HasSwapchain).IsFalse();
            await Assert.That(() => calls.AcquireNextImage(default, 0, default, default, out _)).Throws<PlatformNotSupportedException>();
            await Assert.That(() => calls.QueuePresent(context.GraphicsQueue, default)).Throws<PlatformNotSupportedException>();
        }
    }

    /// <summary>Verifies the function that shares memory is found on a GPU that exports dmabufs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MemoryFdFunction_IsFoundWhenTheGpuExportsDmabufs()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            var function = VulkanMemoryFdFunction.Find(context);

            await Assert.That(function.IsAvailable || !context.CanExportDmabuf).IsTrue();
        }
    }

    /// <summary>Records a viewport and a scissor of the same size.</summary>
    /// <param name="buffer">The command buffer, recording.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    private static void RecordViewportAndScissor(in VulkanCommandBuffer buffer, int width, int height)
    {
        buffer.Calls.CmdSetViewport(buffer.Handle, new(0, 0, width, height, 0, MaxDepth));
        buffer.Calls.CmdSetScissor(buffer.Handle, new(0, 0, (uint)width, (uint)height));
    }
}
