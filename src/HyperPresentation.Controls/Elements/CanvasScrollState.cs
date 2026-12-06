// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>The visible part of a virtual canvas, in device pixels at the app's current zoom.</summary>
/// <param name="Extent">The full size of the virtual content.</param>
/// <param name="Viewport">The canvas size inside its scroll bars, zero before layout.</param>
/// <param name="X">The horizontal offset from the left of the content.</param>
/// <param name="Y">The vertical offset from the top of the content.</param>
[DebuggerDisplay("CanvasScroll ({X}, {Y}), {Viewport} of {Extent}")]
public readonly record struct CanvasScrollState(ControlSize Extent, ControlSize Viewport, double X, double Y);
