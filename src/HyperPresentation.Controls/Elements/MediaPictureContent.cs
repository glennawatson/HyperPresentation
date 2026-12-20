// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>What a <see cref="MediaPlayer"/>'s picture area shows and does; <see cref="ElementMediaPlayers"/> holds the behaviour.</summary>
[DebuggerDisplay("MediaPictureContent {_player}")]
public sealed class MediaPictureContent : ICanvasContent
{
    /// <summary>The player the content belongs to.</summary>
    private readonly MediaPlayer _player;

    /// <summary>Initializes a new instance of the <see cref="MediaPictureContent"/> class.</summary>
    /// <param name="player">The player.</param>
    public MediaPictureContent(MediaPlayer player) => _player = player;

    /// <inheritdoc/>
    bool ICanvasContent.Paint(IFramePass pass, in CanvasFrame frame)
    {
        ElementMediaPlayers.Paint(pass, _player, frame);
        return false;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.PointerDown(in PointerInput pointer, in LayoutRect bounds) => ElementMediaPlayers.PointerDown(_player, pointer);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool ICanvasContent.KeyDown(in KeyInput key, in LayoutRect bounds) => ElementMediaPlayers.KeyDown(_player, key);
}
