// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Draws a tree on the CPU backend in a named theme, over a window of that theme's background, so painted pixels can be read.</summary>
internal sealed class HighContrastRig : IDisposable
{
    /// <summary>The width of the frame.</summary>
    private const int Width = 400;

    /// <summary>The height of the frame.</summary>
    private const int Height = 600;

    /// <summary>The frame's box.</summary>
    private readonly LayoutRect _size;

    /// <summary>Initializes a new instance of the <see cref="HighContrastRig"/> class and draws the tree once.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="content">The tree.</param>
    internal HighContrastRig(ThemeKind theme, IElement content)
        : this(theme, content, Width, Height)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HighContrastRig"/> class with a frame of a given size and draws the tree once.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="content">The tree.</param>
    /// <param name="width">The frame's width.</param>
    /// <param name="height">The frame's height.</param>
    internal HighContrastRig(ThemeKind theme, IElement content, int width, int height)
    {
        _size = new(0, 0, width, height);
        Frame = new(width, height);
        var look = new ControlLook(Themes.For(theme), ControlMetrics.Default, Frame.Shapes, new BlockTextPainter());
        Host = ElementHost.Attach(content, look);
        Host.Resize(_size);
        Paint();
    }

    /// <summary>Gets the frame.</summary>
    internal CpuFrame Frame { get; }

    /// <summary>Gets the host.</summary>
    internal ElementHost Host { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Host.Content.Dispose();
        Host.Dispose();
        Frame.Dispose();
    }

    /// <summary>Lays the tree out and draws it over the window's background.</summary>
    internal void Paint()
    {
        _ = ElementLayout.Update(Host);
        using var pass = Frame.Backend.BeginFrame();
        pass.FillRect(_size, Host.Look.Palette.Window.Background);
        ElementPainter.Paint(pass, Host);
    }
}
