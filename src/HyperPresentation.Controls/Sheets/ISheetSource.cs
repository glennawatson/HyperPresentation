// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// The sheets a sheet view shows, such as a document's pages, slides or scanned images. The view lays them out, scrolls
/// and zooms them, splits them into tiles, caches and schedules the tiles and draws them; the source only says how many sheets there
/// are, how big each is, and draws a part of one into pixels when asked, on a render thread.
/// </summary>
public interface ISheetSource
{
    /// <summary>Gets a number that tells this source's tiles apart from other sources' in a shared cache.</summary>
    int Id { get; }

    /// <summary>Gets the number of sheets.</summary>
    int SheetCount { get; }

    /// <summary>Gets a value indicating whether the source has closed, after which its tiles are no longer drawn.</summary>
    bool IsDisposed { get; }

    /// <summary>
    /// Gets a value indicating whether the source prepares the sheets either side of the one being read, through <see cref="Prepare"/>
    /// and <see cref="PrepareAhead"/>, so a view runs the preparation for it.
    /// </summary>
    bool PreparesNeighbours => false;

    /// <summary>Gets a sheet's size in its own units, such as points; the view's zoom turns units into pixels.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The size.</returns>
    SheetSize SizeOf(int sheet);

    /// <summary>Gets a sheet ready to draw, such as by reading it from a file, before its first tile is drawn.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>One value when the sheet is ready.</returns>
    IObservable<RxVoid> Prepare(int sheet) => ImmutableReturnRxVoidSignal.Instance;

    /// <summary>Warms up what drawing a part of a sheet will need, such as fonts and images, ahead of the request; most sources do nothing.</summary>
    /// <param name="render">The part that will be drawn.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns><see langword="true"/> when something was warmed up.</returns>
    bool PrepareAhead(in SheetRender render, CancellationToken cancellationToken) => false;

    /// <summary>Draws a part of a sheet into premultiplied BGRA pixels. Called on a render thread; it must not touch the UI.</summary>
    /// <param name="render">The sheet, the scale in pixels per unit, and where the target's top left corner falls on the scaled sheet.</param>
    /// <param name="target">The pixels, as wide and tall as the part asked for.</param>
    /// <returns><see langword="true"/> when drawn; <see langword="false"/> leaves the tile undrawn.</returns>
    bool Render(in SheetRender render, RenderTarget target);
}
