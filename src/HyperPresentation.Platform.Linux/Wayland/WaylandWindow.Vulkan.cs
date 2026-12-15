// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// The part of a Wayland window that attaches the Vulkan backend. It runs only where a GPU driver can share images, so it is tested
/// on a machine with a GPU and left out of CI coverage, whose Linux runner has no driver.
/// </summary>
public sealed partial class WaylandWindow
{
    /// <summary>Starts the Vulkan backend on a context, drawing into images the compositor reads as dmabufs.</summary>
    /// <param name="made">The context, which this now owns, or <see langword="null"/> when the machine has no GPU Vulkan can use.</param>
    /// <returns>The backend, or <see langword="null"/> when the GPU or the compositor cannot share frames, so the CPU backend is used.</returns>
    public VulkanRenderBackend? StartVulkan(VulkanContext? made)
    {
        // Frames reach the compositor as dmabufs, so without one that takes them, or a GPU that can export one, the context is let go.
        if (_dmabuf is not { } buffers)
        {
            made?.Dispose();
            return null;
        }

        if (Disposal.KeepIf(made, static context => context.CanExportDmabuf) is not { } context)
        {
            return null;
        }

        var backend = new VulkanRenderBackend(context);
        backend.Resize(_size);
        try
        {
            // The compositor lists the layouts it takes after the global is bound; they must be in before the first buffers are asked for.
            Roundtrip();
            if (backend.TryPresentToDmabufWindow(this))
            {
                WaitUntil(() => buffers.IsSettled);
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

    /// <summary>Starts the Vulkan backend, drawing into images the compositor reads as dmabufs.</summary>
    /// <returns>The backend, or <see langword="null"/> when the GPU or the compositor cannot share frames, so the CPU backend is used.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private VulkanRenderBackend? StartVulkan() => _dmabuf is null ? null : StartVulkan(VulkanContext.TryCreate());

    /// <summary>Waits until the compositor has handled every request sent so far and its events have been read.</summary>
    private void Roundtrip()
    {
        _synced = false;
        _objects.Callback = _connection.NewId();
        Send(DisplayId, WaylandProtocol.DisplaySync, _objects.Callback);
        WaitUntil(() => _synced);
    }
}
