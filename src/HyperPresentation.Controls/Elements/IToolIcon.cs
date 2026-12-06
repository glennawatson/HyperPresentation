// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>An app-owned icon drawn inside a tool button.</summary>
public interface IToolIcon
{
    /// <summary>Draws the icon without allocating or changing the frame's clip.</summary>
    /// <param name="pass">The current frame.</param>
    /// <param name="bounds">The icon's square in window device pixels.</param>
    /// <param name="foreground">The button's foreground color, including its disabled color.</param>
    void Paint(IFramePass pass, in LayoutRect bounds, uint foreground);
}
