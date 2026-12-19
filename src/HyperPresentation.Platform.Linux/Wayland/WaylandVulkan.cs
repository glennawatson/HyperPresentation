// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Starts the Vulkan backend of a Wayland window. It needs a GPU driver that can share images, so it is tested on a machine with a GPU.</summary>
internal static class WaylandVulkan
{
    /// <summary>Starts the Vulkan backend on a context, drawing into images the compositor reads as dmabufs.</summary>
    /// <param name="window">The window.</param>
    /// <param name="made">The context, which this now owns, or <see langword="null"/> when the machine has no GPU Vulkan can use.</param>
    /// <returns>The backend, or <see langword="null"/> when the GPU or the compositor cannot share frames, so the CPU backend is used.</returns>
    internal static VulkanRenderBackend? Start(WaylandWindow window, VulkanContext? made)
    {
        // Frames reach the compositor as dmabufs, so without one that takes them, or a GPU that can export one, the context is let go.
        if (window.Dmabuf is not { } buffers)
        {
            made?.Dispose();
            return null;
        }

        if (Disposal.KeepIf(made, static context => context.CanExportDmabuf) is not { } context)
        {
            return null;
        }

        var backend = new VulkanRenderBackend(context);
        backend.Resize(window.ClientSize);
        try
        {
            // The compositor lists the layouts it takes after the global is bound; they must be in before the first buffers are asked for.
            window.Roundtrip();
            if (backend.TryPresentToDmabufWindow(window))
            {
                window.WaitUntil(() => buffers.IsSettled);
                if (!buffers.HasFailed)
                {
                    return backend;
                }
            }
        }
        catch (TimeoutException)
        {
            // A compositor that never answers for the buffers is treated as one that refused them.
        }

        backend.Dispose();
        buffers.Release();
        return null;
    }
}
