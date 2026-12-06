// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>The colours and outline of one framed control in one state.</summary>
/// <param name="Fill">The inside.</param>
/// <param name="Outline">The outline.</param>
/// <param name="Line">The outline thickness in device pixels.</param>
/// <param name="Text">The label.</param>
[DebuggerDisplay("FrameColors: fill {Fill,h} outline {Outline,h}")]
public readonly record struct FrameColors(uint Fill, uint Outline, int Line, uint Text);
