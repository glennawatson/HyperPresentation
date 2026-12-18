// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A command to the playback worker: where to be, and whether to play on from there.</summary>
/// <param name="Position">The place in the media, in seconds.</param>
/// <param name="Play">Whether to play on from the place.</param>
/// <param name="Preview">When not playing, whether to show the picture at the place.</param>
[DebuggerDisplay("MediaRequest: {Position} s, play {Play}, preview {Preview}")]
public readonly record struct MediaRequest(double Position, bool Play, bool Preview);
