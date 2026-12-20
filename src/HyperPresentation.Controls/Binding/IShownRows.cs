// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>The rows an <see cref="ItemList{TItem}"/> has an element show, whatever a row of the element is made of.</summary>
internal interface IShownRows
{
    /// <summary>Gets the rows the user opens, or <see langword="null"/> for an element whose rows are only chosen.</summary>
    IObservable<int>? Activated { get; }

    /// <summary>Gets what keeps watch for the end of the rows, or <see langword="null"/> for an element that does not.</summary>
    EndWatch? End { get; }

    /// <summary>Has the element show rows, each made when it is first looked at.</summary>
    /// <param name="count">How many rows there are.</param>
    /// <param name="measured">How many of them to look at when the element finds how wide it needs to be.</param>
    void Show(int count, int measured);

    /// <summary>Forgets every row, so each is made again.</summary>
    void Forget();

    /// <summary>Forgets some rows, so each is made again.</summary>
    /// <param name="start">The first row.</param>
    /// <param name="count">How many rows.</param>
    void Forget(int start, int count);

    /// <summary>Chooses a row.</summary>
    /// <param name="index">The row, or -1 for none.</param>
    void Select(int index);
}
