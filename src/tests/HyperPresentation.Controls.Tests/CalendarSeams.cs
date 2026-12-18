// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Reads the band a run of days draws across a week, to find a seam between its cells.</summary>
internal static class CalendarSeams
{
    /// <summary>The pixels read at each join: the one before it and the one after it.</summary>
    private const int PerJoin = 2;

    /// <summary>Reads the pixels either side of every join between two cells of a week, halfway down the cells, where a seam would show.</summary>
    /// <param name="driver">The driver, whose last frame is read.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="row">The week, from 0.</param>
    /// <returns>The pixels, as 0xAARRGGBB: the pixel before each join then the pixel after it.</returns>
    internal static uint[] BandRow(ElementDriver driver, CalendarView calendar, int row)
    {
        var look = driver.Host.Look;
        var pixels = new uint[(CalendarView.DaysInWeek - 1) * PerJoin];
        for (var column = 1; column < CalendarView.DaysInWeek; column++)
        {
            var cell = CalendarPainter.CellBounds(look, calendar.Bounds, (row * CalendarView.DaysInWeek) + column);
            var y = (int)(cell.Y + (cell.Height / PerJoin));
            var at = (column - 1) * PerJoin;
            pixels[at] = driver.Frame.Pixel((int)cell.X - 1, y);
            pixels[at + 1] = driver.Frame.Pixel((int)cell.X, y);
        }

        return pixels;
    }

    /// <summary>Gets whether a row of pixels is one colour that is not the background, which is a band with no seam.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="background">The calendar's colour where nothing is drawn.</param>
    /// <returns><see langword="true"/> when every pixel is the band's colour.</returns>
    internal static bool IsSolidBand(uint[] pixels, uint background) => SeamAt(pixels, background) == -1;

    /// <summary>Finds the first pixel of a row that breaks the band.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="background">The calendar's colour where nothing is drawn.</param>
    /// <returns>The pixel's place, or -1 when the row is one band.</returns>
    internal static int SeamAt(uint[] pixels, uint background)
    {
        var band = pixels[0];
        return band == background ? 0 : Array.FindIndex(pixels, pixel => pixel != band);
    }
}
