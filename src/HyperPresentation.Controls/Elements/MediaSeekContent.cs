// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>What a <see cref="MediaBar"/>'s seek bar shows and does; <see cref="ElementMediaBars"/> holds the behaviour.</summary>
[DebuggerDisplay("MediaSeekContent {_bar}")]
public sealed class MediaSeekContent : ICanvasContent
{
    /// <summary>The bar the content belongs to.</summary>
    private readonly MediaBar _bar;

    /// <summary>Initializes a new instance of the <see cref="MediaSeekContent"/> class.</summary>
    /// <param name="bar">The bar.</param>
    public MediaSeekContent(MediaBar bar) => _bar = bar;

    /// <summary>Gets the look of the last frame, which turns a pointer's place into a position; <see langword="null"/> before the first frame.</summary>
    public ControlLook? Look { get; private set; }

    /// <inheritdoc/>
    bool ICanvasContent.Paint(IFramePass pass, in CanvasFrame frame)
    {
        Look = frame.Look;
        ElementMediaBars.Paint(pass, _bar, frame);
        return false;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.PointerDown(in PointerInput pointer, in LayoutRect bounds) => ElementMediaBars.PointerDown(_bar, Look, pointer, bounds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.PointerMoved(in PointerInput pointer, in LayoutRect bounds) => ElementMediaBars.PointerMoved(_bar, Look, pointer, bounds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.PointerUp(in PointerInput pointer, in LayoutRect bounds) => ElementMediaBars.PointerUp(_bar);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.KeyDown(in KeyInput key, in LayoutRect bounds) => ElementMediaBars.Key(_bar, key.Key);
}
