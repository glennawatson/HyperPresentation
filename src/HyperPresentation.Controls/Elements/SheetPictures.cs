// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws the pictures of a <see cref="SheetView"/>'s marks. Each goes to the render backend once, and is let go when no mark shows it.</summary>
internal static class SheetPictures
{
    /// <summary>Draws a picture over an area, stretched to fill it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="view">The view, which keeps the surface.</param>
    /// <param name="image">The picture.</param>
    /// <param name="area">The area in the window.</param>
    internal static void Draw(IFramePass pass, IRenderSurfaceFactory maker, SheetView view, ImagePixels image, in LayoutRect area)
    {
        var surface = SurfaceOf(maker, view.Pictures, new(image, view.Rotation));
        pass.DrawSurface(surface, area, true);
    }

    /// <summary>Lets go of the pictures no mark shows any more.</summary>
    /// <param name="kept">The pictures kept.</param>
    /// <param name="marks">The marks shown now.</param>
    internal static void Trim(List<SheetPicture> kept, IReadOnlyList<SheetMark> marks)
    {
        for (var at = kept.Count - 1; at >= 0; at--)
        {
            if (IsShown(kept[at].Image, marks))
            {
                continue;
            }

            kept[at].Surface.Dispose();
            kept.RemoveAt(at);
        }
    }

    /// <summary>Gets the surface holding a picture, making it when the picture, its rotation or the backend is new.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="kept">The pictures kept.</param>
    /// <param name="wanted">The picture, and how it is turned.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface SurfaceOf(IRenderSurfaceFactory maker, List<SheetPicture> kept, in TurnedPicture wanted)
    {
        for (var at = 0; at < kept.Count; at++)
        {
            var picture = kept[at];
            if (!ReferenceEquals(picture.Image, wanted.Image))
            {
                continue;
            }

            if (ReferenceEquals(picture.Maker, maker) && picture.Rotation == wanted.Rotation)
            {
                return picture.Surface;
            }

            picture.Surface.Dispose();
            kept.RemoveAt(at);
            break;
        }

        var surface = wanted.Rotation == SheetRotation.None ? ElementImages.Upload(maker, wanted.Image) : Upload(maker, wanted);
        kept.Add(new(wanted.Image, maker, surface, wanted.Rotation));
        return surface;
    }

    /// <summary>Puts a picture on the render backend, turned.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="picture">The picture.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface Upload(IRenderSurfaceFactory maker, in TurnedPicture picture)
    {
        var image = picture.Image;
        var surface = SheetRotations.IsSideways(picture.Rotation) ? maker.Create(image.Height, image.Width) : maker.Create(image.Width, image.Height);
        _ = surface.Write(picture, SheetRotations.CopyTurned);
        return surface;
    }

    /// <summary>Gets whether a mark shows a picture.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="marks">The marks.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    private static bool IsShown(ImagePixels image, IReadOnlyList<SheetMark> marks)
    {
        for (var at = 0; at < marks.Count; at++)
        {
            if (ReferenceEquals(marks[at].Picture, image))
            {
                return true;
            }
        }

        return false;
    }
}
