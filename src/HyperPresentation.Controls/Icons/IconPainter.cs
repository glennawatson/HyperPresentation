// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// Finds a control's icon by name and draws it from the window's cached surfaces, which allocates nothing once the surface exists.
/// A surface is written from baked rows, never from a picture file.
/// </summary>
public static class IconPainter
{
    /// <summary>Finds the icon of a name among the icons of the screens that are open.</summary>
    /// <param name="look">The look, which carries the window's icons.</param>
    /// <param name="name">The icon's name; empty finds nothing.</param>
    /// <returns>The icon, or <see langword="null"/> when no open screen has one of that name, so the control shows its glyph.</returns>
    public static IconImage? Find(ControlLook look, string name)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(name);
        IconImage? image = null;
        return name.Length > 0 && look.Icons?.TryGet(name, out image) == true ? image : null;
    }

    /// <summary>Draws an icon in a square, in a colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look, whose shape cache keeps the icon's surface.</param>
    /// <param name="image">The icon, or <see langword="null"/> for none, which draws nothing.</param>
    /// <param name="area">The square in device pixels.</param>
    /// <param name="argb">The control's text colour as 0xAARRGGBB.</param>
    /// <returns><see langword="true"/> when the icon was drawn.</returns>
    public static bool Draw(IFramePass pass, ControlLook look, IconImage? image, in LayoutRect area, uint argb)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var side = (int)Math.Round(Math.Min(area.Width, area.Height));
        if (image is null || side < 1)
        {
            return false;
        }

        // A size the build did not bake is drawn from the next size up, scaled down, so nothing is converted here.
        var baked = image.LevelFor(side).Size;
        var surface = look.Shapes.Icon(new(image, baked, image.ColorFor(argb)));
        var x = Math.Round(area.X + ((area.Width - side) * Ink.Half));
        var y = Math.Round(area.Y + ((area.Height - side) * Ink.Half));
        pass.DrawSurface(surface, new(x, y, side, side), baked != side);
        return true;
    }
}
