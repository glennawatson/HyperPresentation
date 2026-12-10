// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>An app icon that fills its box with the colour it is given.</summary>
internal sealed record PaintedIcon : IToolIcon
{
    /// <inheritdoc/>
    public void Paint(IFramePass pass, in LayoutRect bounds, uint foreground) => pass.FillRect(bounds, foreground);
}
