// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window that takes or refuses shared frames, hands out the frame index it is told to, and records what it was shown.</summary>
[DebuggerDisplay("ScriptedDmabufWindow: {Offers} offers, {Shown.Count} shown")]
internal sealed class ScriptedDmabufWindow : IDmabufWindow
{
    /// <summary>Gets or sets a value indicating whether the window takes the frames it is offered.</summary>
    internal bool Accepts { get; set; } = true;

    /// <summary>Gets or sets the index handed out as the free frame.</summary>
    internal int FreeFrame { get; set; }

    /// <summary>Gets or sets what runs when a free frame is asked for.</summary>
    internal Action? Taking { get; set; }

    /// <summary>Gets the number of times frames were offered.</summary>
    internal int Offers { get; private set; }

    /// <summary>Gets the frames of the last offer.</summary>
    internal DmabufFrame[] Frames { get; private set; } = [];

    /// <summary>Gets the indices that were shown.</summary>
    internal List<int> Shown { get; } = [];

    /// <inheritdoc/>
    public bool SetFrames(ReadOnlySpan<DmabufFrame> frames)
    {
        Offers++;
        Frames = frames.ToArray();

        // The window owns the descriptors it is handed.
        VulkanDmabufChain.CloseAll(frames);
        return Accepts;
    }

    /// <inheritdoc/>
    public int TakeFreeFrame()
    {
        Taking?.Invoke();
        return FreeFrame;
    }

    /// <inheritdoc/>
    public void ShowFrame(int index) => Shown.Add(index);
}
