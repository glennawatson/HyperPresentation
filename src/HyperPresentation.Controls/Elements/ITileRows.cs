// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element that shows pictures with captions the person can choose and open, such as a <see cref="TileView"/>. A layout's
/// <c>itemList</c> fills one from a view model's items.
/// </summary>
public interface ITileRows : IElement
{
    /// <summary>Gets or sets the tiles, in order.</summary>
    IReadOnlyList<Tile> Tiles { get; set; }

    /// <summary>Gets or sets the chosen tile, or -1 for none. Setting it from code signals nothing.</summary>
    int SelectedIndex { get; set; }

    /// <summary>Gets the choices the user makes, with the chosen tile.</summary>
    IObservable<int> SelectedIndexChanged { get; }

    /// <summary>Gets the tiles the user opens, by their place.</summary>
    IObservable<int> Activated { get; }
}
