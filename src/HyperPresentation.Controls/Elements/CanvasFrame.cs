// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Where and when a canvas is drawn.</summary>
/// <param name="Bounds">The canvas's viewport in window device pixels, excluding its scroll bars.</param>
/// <param name="Clip">The visible part of the viewport after clipping by any surrounding view.</param>
/// <param name="Look">The look, for content that draws in the controls' colours and text.</param>
/// <param name="Clock">The time the frame shows, in seconds, which animations follow.</param>
/// <param name="HasKeyboard">Whether the canvas has the keyboard.</param>
[DebuggerDisplay("CanvasFrame {Bounds}")]
public readonly record struct CanvasFrame(LayoutRect Bounds, LayoutRect Clip, ControlLook Look, double Clock, bool HasKeyboard);
