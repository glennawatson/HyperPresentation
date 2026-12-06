// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>An app icon bound into the generated command bar.</summary>
public sealed class CommandBarModel : IToolIcon
{
    /// <summary>Gets the icon the layout binds.</summary>
    public IToolIcon Icon => this;

    /// <summary>Gets the last box the button drew the icon in.</summary>
    internal LayoutRect LastPaint { get; private set; }

    /// <inheritdoc/>
    public void Paint(IFramePass pass, in LayoutRect bounds, uint foreground)
    {
        LastPaint = bounds;
        pass.FillRect(bounds, foreground);
    }
}
