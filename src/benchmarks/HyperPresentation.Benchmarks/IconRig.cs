// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Icons;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// A bar of tool buttons that show baked icons, a bar that shows glyphs, and the icon sets they are drawn with, all drawn through one render
/// backend, so the icon benchmarks measure the same work on each backend. The steady bars keep their icons for as long as the rig lives. The
/// cold bar keeps none until a row opens its screen, so a row that opens it loads the icon, draws it for the first time and lets it go.
/// The rig checks, when it is made, that each row measures what its name says: it throws when a bar did not draw icons or a cold row did
/// not upload and free one.
/// </summary>
[DebuggerDisplay("IconRig: {_backend}")]
internal sealed class IconRig : IDisposable
{
    /// <summary>The frame width in pixels.</summary>
    internal const int FrameWidth = 640;

    /// <summary>The frame height in pixels.</summary>
    internal const int FrameHeight = 80;

    /// <summary>How many buttons are in the bar.</summary>
    private const int Buttons = 12;

    /// <summary>How many colours the steady bars draw the icon in, the light palette and the dark one, which is how many surfaces it makes.</summary>
    private const int Colours = 2;

    /// <summary>The name of the screen the bar belongs to.</summary>
    private const string ScreenName = "Benchmarks.Bar";

    /// <summary>The name of the icon every button shows.</summary>
    private const string IconName = "square";

    /// <summary>The background every frame is cleared to, which alternates in its lowest bit from frame to frame.</summary>
    private const uint Background = 0xFF303030;

    /// <summary>The bytes of an SVG that fills a rounded square with the text colour.</summary>
    private static readonly byte[] SquareBytes =
        [.. """<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 16 16"><rect x="2" y="2" width="12" height="12" rx="3" fill="currentColor"/></svg>"""u8];

    /// <summary>The icon declared as the layout would.</summary>
    private static readonly IconDeclaration Declaration = new(IconName, "square.svg", string.Empty, "true", string.Empty, 0, 0);

    /// <summary>The backend every bar is drawn through, which the caller owns.</summary>
    private readonly IRenderBackend _backend;

    /// <summary>The backend's cached shapes, which the steady bars draw with.</summary>
    private readonly ShapeCache _shapes;

    /// <summary>The window's set of icons, which the steady bars keep open.</summary>
    private readonly IconSet _set;

    /// <summary>The cached shapes the cold bar draws with, apart from the steady bars' so that a row's eviction cannot touch theirs.</summary>
    private readonly ShapeCache _coldShapes;

    /// <summary>The set of icons the cold bar draws with, which holds nothing until a row opens the bar's screen.</summary>
    private readonly IconSet _coldSet;

    /// <summary>The screen of the bars, baked as the build bakes it.</summary>
    private readonly BakedScreen _screen;

    /// <summary>The bar whose buttons show icons from a set, in the light palette.</summary>
    private readonly ElementHost _light;

    /// <summary>The bar whose buttons show icons from a set, in the dark palette.</summary>
    private readonly ElementHost _dark;

    /// <summary>The bar whose buttons show glyphs.</summary>
    private readonly ElementHost _glyphs;

    /// <summary>The bar that has no icons open until a row opens its screen.</summary>
    private readonly ElementHost _cold;

    /// <summary>How many frames have been drawn, whose lowest bit picks the background.</summary>
    private uint _frames;

    /// <summary>Initializes a new instance of the <see cref="IconRig"/> class.</summary>
    /// <param name="backend">The backend to draw through, already sized to the frame.</param>
    /// <param name="target">The baked format the backend reads.</param>
    /// <exception cref="InvalidOperationException">A row would not measure what its name says.</exception>
    internal IconRig(IRenderBackend backend, BakeTarget target)
    {
        _backend = backend;
        var baked = IconBaker.Bake(SquareBytes, Declaration, target, CancellationToken.None);
        _screen = new(ScreenName, target, [IconName], _ => baked.Bytes);
        _shapes = new(backend.Surfaces);
        _set = new(target, _shapes);
        _coldShapes = new(backend.Surfaces);
        _coldSet = new(target, _coldShapes);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _light = ElementHost.Attach(Bar(IconName, _screen), look with { Icons = _set });
        _dark = ElementHost.Attach(Bar(IconName, _screen), look with { Palette = SoftPalettes.Dark, Icons = _set });
        _glyphs = ElementHost.Attach(Bar(string.Empty, null), look);
        _cold = ElementHost.Attach(Bar(IconName, _screen), look with { Shapes = _coldShapes, Icons = _coldSet });
        ScreenIcons.Release(_cold.Content);
        _light.Resize(new(0, 0, FrameWidth, FrameHeight));
        _dark.Resize(_light.Viewport);
        _glyphs.Resize(_light.Viewport);
        _cold.Resize(_light.Viewport);
        Verify();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _light.Dispose();
        _dark.Dispose();
        _glyphs.Dispose();
        _cold.Dispose();
        _set.Dispose();
        _coldSet.Dispose();
        _shapes.Dispose();
        _coldShapes.Dispose();
    }

    /// <summary>Draws a frame that is only the background, which is what every other frame costs before it draws a button.</summary>
    internal void EmptyFrame()
    {
        using var pass = _backend.BeginFrame();
        _frames++;
        pass.Clear(Background ^ (_frames & 1));
    }

    /// <summary>Draws the bar of glyph buttons.</summary>
    internal void GlyphBarFrame() => Paint(_glyphs);

    /// <summary>Draws the bar of buttons that show a baked icon, from its cached surface.</summary>
    internal void IconBarFrame() => Paint(_light);

    /// <summary>Draws the same bar in the light palette and then in the dark one, as a window does when its theme changes back and forth.</summary>
    internal void ColourChangeFrames()
    {
        Paint(_light);
        Paint(_dark);
    }

    /// <summary>Opens a screen's lease on a set that holds nothing and leaves it again, so the icon is loaded and then freed.</summary>
    internal void OpenAndLeaveScreen() => _coldSet.Open(_screen).Dispose();

    /// <summary>Opens the cold bar's screen, draws its first frame so the icon is made into a surface for the first time, and leaves, which frees it.</summary>
    internal void OpenFirstFrameAndLeave()
    {
        ScreenIcons.Open(_cold.Content, _coldSet);
        Paint(_cold);
        ScreenIcons.Release(_cold.Content);
    }

    /// <summary>Makes a bar of tool buttons.</summary>
    /// <param name="iconName">The icon name of each button, or empty for none.</param>
    /// <param name="screen">The screen the bar's icons are baked for, or <see langword="null"/> for none.</param>
    /// <returns>The bar.</returns>
    private static Row Bar(string iconName, BakedScreen? screen)
    {
        var row = new Row();
        row.ElementState.Screen = screen;
        for (var i = 0; i < Buttons; i++)
        {
            row.Add(new ToolButton { Glyph = GlyphKind.Star, IconName = iconName, AccessibleName = "Action" });
        }

        return row;
    }

    /// <summary>Checks that each row measures what its name says, after the caches are warm.</summary>
    /// <exception cref="InvalidOperationException">A bar did not draw icons, or a cold row did not upload and free one.</exception>
    private void Verify()
    {
        GlyphBarFrame();
        if (_set.SurfaceCount != 0)
        {
            throw new InvalidOperationException($"The glyph bar made {_set.SurfaceCount} icon surfaces, so the glyph rows would measure icons.");
        }

        IconBarFrame();
        if (_set.SurfaceCount != 1)
        {
            throw new InvalidOperationException($"The icon bar made {_set.SurfaceCount} icon surfaces, not 1, so the icon rows would not measure icons.");
        }

        // The icon is drawn in the text colour, so the dark palette makes a second surface of it rather than reusing the light one.
        ColourChangeFrames();
        if (_set.SurfaceCount != Colours)
        {
            throw new InvalidOperationException($"The two colours made {_set.SurfaceCount} icon surfaces, not {Colours}, so the colour rows would not measure a second colour.");
        }

        OpenAndLeaveScreen();
        if (_coldSet.Count != 0 || _coldSet.SurfaceCount != 0)
        {
            throw new InvalidOperationException("The cold set kept an icon after its screen was left.");
        }

        ScreenIcons.Open(_cold.Content, _coldSet);
        Paint(_cold);
        if (_coldSet.SurfaceCount != 1)
        {
            throw new InvalidOperationException("The first frame of the cold bar did not make the icon's surface, so the first-frame row would not measure an upload.");
        }

        ScreenIcons.Release(_cold.Content);
        if (_coldSet.SurfaceCount != 0)
        {
            throw new InvalidOperationException("Leaving the cold bar's screen did not free the icon's surface.");
        }
    }

    /// <summary>
    /// Draws one host into the backend's frame, over a background that differs from the frame before. A backend shows a frame that matches
    /// the last one again without drawing it, so without the change a GPU row would time that repeat and never the drawing or an upload.
    /// </summary>
    /// <param name="host">The host to draw.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _backend.BeginFrame();
        _frames++;
        pass.Clear(Background ^ (_frames & 1));
        ElementPainter.Paint(pass, host);
    }
}
