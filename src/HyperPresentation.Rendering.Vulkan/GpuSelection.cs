// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The GPU the context picked.</summary>
[DebuggerDisplay("GpuSelection {Name}, score {Score}")]
public readonly record struct GpuSelection
{
    /// <summary>Initializes a new instance of the <see cref="GpuSelection"/> struct.</summary>
    /// <param name="physicalDevice">The physical device handle.</param>
    /// <param name="name">The driver's name for the GPU.</param>
    /// <param name="queueFamily">The first queue family that can draw.</param>
    /// <param name="score">3 for a discrete GPU, 2 for an integrated one and 1 for anything else.</param>
    /// <param name="canExportDmabuf">Whether the GPU can export memory as a dmabuf.</param>
    /// <param name="hasSwapchain">Whether the GPU has the extension that presents images to a window.</param>
    /// <param name="hasForeignQueue">Whether the GPU has the extension that hands images to another driver.</param>
    public GpuSelection(nint physicalDevice, string name, uint queueFamily, int score, bool canExportDmabuf, bool hasSwapchain, bool hasForeignQueue)
    {
        PhysicalDevice = physicalDevice;
        Name = name;
        QueueFamily = queueFamily;
        Score = score;
        CanExportDmabuf = canExportDmabuf;
        HasSwapchain = hasSwapchain;
        HasForeignQueue = hasForeignQueue;
    }

    /// <summary>Initializes a new instance of the <see cref="GpuSelection"/> struct for a GPU without the foreign queue extension.</summary>
    /// <param name="physicalDevice">The physical device handle.</param>
    /// <param name="name">The driver's name for the GPU.</param>
    /// <param name="queueFamily">The first queue family that can draw.</param>
    /// <param name="score">3 for a discrete GPU, 2 for an integrated one and 1 for anything else.</param>
    /// <param name="canExportDmabuf">Whether the GPU can export memory as a dmabuf.</param>
    /// <param name="hasSwapchain">Whether the GPU has the extension that presents images to a window.</param>
    public GpuSelection(nint physicalDevice, string name, uint queueFamily, int score, bool canExportDmabuf, bool hasSwapchain)
        : this(physicalDevice, name, queueFamily, score, canExportDmabuf, hasSwapchain, false)
    {
    }

    /// <summary>Gets the driver's name for the GPU.</summary>
    public string Name { get; }

    /// <summary>Gets the first queue family that can draw.</summary>
    public uint QueueFamily { get; }

    /// <summary>Gets the score: 3 for a discrete GPU, 2 for an integrated one and 1 for anything else.</summary>
    public int Score { get; }

    /// <summary>Gets a value indicating whether the GPU can export memory as a dmabuf.</summary>
    public bool CanExportDmabuf { get; }

    /// <summary>Gets a value indicating whether the GPU has the extension that presents images to a window.</summary>
    public bool HasSwapchain { get; }

    /// <summary>Gets a value indicating whether the GPU has the extension that hands images to another driver.</summary>
    public bool HasForeignQueue { get; }

    /// <summary>Gets a value indicating whether the GPU has the extensions that lay a shared image out as a DRM format modifier says.</summary>
    public bool HasDrmFormatModifier { get; init; }

    /// <summary>Gets a value indicating whether shared images are laid out as a DRM format modifier says, which needs both the dmabuf export and the modifier extensions.</summary>
    public bool UsesDrmFormatModifier => CanExportDmabuf && HasDrmFormatModifier;

    /// <summary>Gets the physical device handle. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint PhysicalDevice { get; }
}
