// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a lost GPU drops frames and reports itself instead of throwing from the draw loop. The tests skip on machines with no Vulkan driver.</summary>
public sealed class VulkanDeviceLostTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The colour a frame is cleared to.</summary>
    private const uint White = 0xFFFF_FFFF;

    /// <summary>The width of the test frames.</summary>
    private const int Side = 8;

    /// <summary>The side a frame is resized to.</summary>
    private const int LargerSide = 16;

    /// <summary>The bytes in a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>What the exception says.</summary>
    private const string Failure = "The GPU could not do it.";

    /// <summary>Verifies a lost device is remembered once any call says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoteResult_DeviceLost_IsRemembered()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            var beforeLoss = context.IsLost;
            var afterLoss = context.NoteResult(VkResultNames.DeviceLost);
            var later = context.NoteResult(VkConstants.Success);

            await Assert.That(beforeLoss).IsFalse();
            await Assert.That(afterLoss).IsTrue();
            await Assert.That(later).IsTrue();
            await Assert.That(context.IsLost).IsTrue();
        }
    }

    /// <summary>Verifies any other result leaves the device as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task NoteResult_AnyOtherResult_LeavesTheDeviceAlone()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            Gen.Int.Where(static result => result != VkResultNames.DeviceLost).Sample(result => !context.NoteResult(result), iter: FuzzCounts.Iterations);

            await Assert.That(context.IsLost).IsFalse();
        }
    }

    /// <summary>Verifies commands that find the device lost start nothing, so the frame is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Commands_OnALostDevice_DropTheFrame()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            using var commands = new VulkanFrameCommands(context);
            _ = context.NoteResult(VkResultNames.DeviceLost);

            await Assert.That(commands.Begin()).IsFalse();
            await Assert.That(commands.SubmitAndWait()).IsFalse();
        }
    }

    /// <summary>Verifies a call that finds the device lost while commands are submitted drops the frame without an exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settled_GoesOnForSuccess_DropsForALostDevice_AndThrowsForAnythingElse()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            using var commands = new VulkanFrameCommands(context);

            await Assert.That(commands.Settled(VkConstants.Success, Failure)).IsTrue();
            await Assert.That(() => commands.Settled(VkResultNames.OutOfDeviceMemory, Failure)).Throws<InvalidOperationException>().WithMessage($"{Failure} (VK_ERROR_OUT_OF_DEVICE_MEMORY (-2))");
            await Assert.That(commands.Settled(VkResultNames.DeviceLost, Failure)).IsFalse();
            await Assert.That(commands.Settled(VkConstants.Success, Failure)).IsTrue();
        }
    }

    /// <summary>Verifies a backend on a lost device says it is not alive, drops its frames without an exception, and reads no pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backend_OnALostDevice_IsNotAliveAndDropsFrames()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var gpu = new VulkanRenderBackend(context);
        gpu.Resize(new(Side, Side));
        var pixels = new byte[Side * Side * BytesPerPixel];
        var aliveBefore = gpu.IsAlive;

        _ = context.NoteResult(VkResultNames.DeviceLost);
        using (var pass = gpu.BeginFrame())
        {
            pass.Clear(White);
        }

        gpu.ReadPixels(pixels);
        gpu.Resize(new(LargerSide, LargerSide));

        await Assert.That(aliveBefore).IsTrue();
        await Assert.That(gpu.IsAlive).IsFalse();
        await Assert.That(Array.TrueForAll(pixels, static pixel => pixel == 0)).IsTrue();
    }
}
