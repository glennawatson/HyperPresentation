// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks Vulkan commands the backends record. The tests skip on machines with no Vulkan driver.</summary>
public sealed class VulkanCommandsTests
{
    /// <summary>The width of the test images.</summary>
    private const int Width = 32;

    /// <summary>The height of the test images.</summary>
    private const int Height = 16;

    /// <summary>Verifies a copy of a whole image into another is recorded and the GPU finishes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopyImage_IsRecordedAndFinishes()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        bool began;
        bool finished;
        using (context)
        {
            using var source = new VulkanImage(context, Width, Height, VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination);
            using var destination = new VulkanImage(context, Width, Height, VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination);
            using var commands = new VulkanFrameCommands(context);

            began = commands.Begin();
            VulkanCommands.CopyImage(commands.Buffer, source.Handle, destination.Handle, Width, Height);
            finished = commands.SubmitAndWait();
        }

        await Assert.That(began).IsTrue();
        await Assert.That(finished).IsTrue();
    }
}
