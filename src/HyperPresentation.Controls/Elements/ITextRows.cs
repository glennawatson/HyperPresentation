// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element that shows rows of text and lets the user choose one, such as a <see cref="ListView"/> or a <see cref="ComboBox"/>.
/// A layout's <c>itemList</c> fills one from a view model's items.
/// </summary>
public interface ITextRows : IElement
{
    /// <summary>Gets or sets the rows' text, in order.</summary>
    IReadOnlyList<string> Items { get; set; }

    /// <summary>Gets or sets the chosen row, or -1 for none. Setting it from code signals nothing.</summary>
    int SelectedIndex { get; set; }

    /// <summary>Gets the choices the user makes, with the chosen row.</summary>
    IObservable<int> SelectedIndexChanged { get; }
}
