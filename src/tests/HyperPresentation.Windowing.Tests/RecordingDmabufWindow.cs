// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window that takes GPU frames as dmabufs and only counts what it is given.</summary>
[DebuggerDisplay("RecordingDmabufWindow: {Offers} offers")]
internal sealed class RecordingDmabufWindow : IDmabufWindow
{
    /// <summary>Gets how many times the GPU offered frames.</summary>
    internal int Offers { get; private set; }

    /// <inheritdoc/>
    public bool SetFrames(ReadOnlySpan<DmabufFrame> frames)
    {
        Offers++;
        return true;
    }

    /// <inheritdoc/>
    public int TakeFreeFrame() => -1;

    /// <inheritdoc/>
    public void ShowFrame(int index)
    {
    }
}
