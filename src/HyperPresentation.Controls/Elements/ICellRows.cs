// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element that shows rows of cells the person can choose and open, such as a <see cref="Table"/>. A layout's <c>itemList</c>
/// with <c>cells</c> fills one from a view model's items.
/// </summary>
public interface ICellRows : IElement
{
    /// <summary>Gets or sets the rows, each with its cells' text in the columns' order.</summary>
    IReadOnlyList<IReadOnlyList<string>> Rows { get; set; }

    /// <summary>Gets or sets the chosen row, or -1 for none. Setting it from code signals nothing.</summary>
    int SelectedIndex { get; set; }

    /// <summary>Gets the choices the user makes, with the chosen row.</summary>
    IObservable<int> SelectedIndexChanged { get; }

    /// <summary>Gets the rows the user opens, by their place.</summary>
    IObservable<int> Activated { get; }
}
