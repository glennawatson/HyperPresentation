// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>Controls how both axes of an overflowing control's scroll bars are drawn.</summary>
/// <param name="AlwaysShowTrack">Whether the track and the full-width thumb show at rest.</param>
/// <param name="TrackColor">The track's premultiplied BGRA color, or null for the palette color.</param>
/// <param name="ThumbColor">The thumb's premultiplied BGRA color in all states, or null for the palette colors.</param>
[DebuggerDisplay("ScrollBarStyle Track={TrackColor,h} Thumb={ThumbColor,h}")]
public readonly record struct ScrollBarStyle(bool AlwaysShowTrack, uint? TrackColor, uint? ThumbColor);
