// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A frame output that records nothing on the GPU and counts what it is asked to do.</summary>
[DebuggerDisplay("RecordingFrameOutput: {Copies} copies, {Presents} presents")]
internal sealed class RecordingFrameOutput : IVulkanFrameOutput
{
    /// <inheritdoc/>
    public VulkanSubmitSync Sync => default;

    /// <summary>Gets the number of copies asked for.</summary>
    internal int Copies { get; private set; }

    /// <summary>Gets the number of presents asked for.</summary>
    internal int Presents { get; private set; }

    /// <inheritdoc/>
    public void Resize(int width, int height)
    {
        // There are no images to size.
    }

    /// <inheritdoc/>
    public void RecordCopy(VulkanCommandBuffer commandBuffer, VulkanFrameTarget frame) => Copies++;

    /// <inheritdoc/>
    public void Present() => Presents++;

    /// <inheritdoc/>
    public void Dispose()
    {
        // There is nothing to free.
    }
}
