// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks a frame whose device is lost after the commands were recorded and before they were submitted.</summary>
public sealed class VulkanSubmitLossTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 8;

    /// <summary>Verifies a frame whose device is lost while the copy is recorded is dropped, and the output is not asked to show it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ADeviceLostBeforeTheSubmit_DropsTheFrame()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using var owner = context;
        using var frame = new VulkanFrameResources(context);
        frame.Resize(Side, Side);
        var output = new LosingFrameOutput(context);

        var kept = VulkanFrameRecorder.Render(frame, [], null, [], output);

        await Assert.That(kept).IsFalse();
        await Assert.That(output.Copies).IsEqualTo(1);
        await Assert.That(output.Presents).IsEqualTo(0);
        await Assert.That(context.IsLost).IsTrue();
    }

    /// <summary>A frame output that loses the device when it is asked to record its copy.</summary>
    /// <param name="context">The context whose device is lost.</param>
    [DebuggerDisplay("LosingFrameOutput: {Copies} copies, {Presents} presents")]
    private sealed class LosingFrameOutput(VulkanContext context) : IVulkanFrameOutput
    {
        /// <inheritdoc/>
        public VulkanSubmitSync Sync => default;

        /// <summary>Gets the number of copies asked for.</summary>
        public int Copies { get; private set; }

        /// <summary>Gets the number of presents asked for.</summary>
        public int Presents { get; private set; }

        /// <inheritdoc/>
        public void Resize(int width, int height)
        {
            // There are no images to size.
        }

        /// <inheritdoc/>
        public void RecordCopy(VulkanCommandBuffer commandBuffer, VulkanFrameTarget frame)
        {
            Copies++;
            _ = context.NoteResult(VkResultNames.DeviceLost);
        }

        /// <inheritdoc/>
        public void Present() => Presents++;

        /// <inheritdoc/>
        public void Dispose()
        {
            // There is nothing to free.
        }
    }
}
