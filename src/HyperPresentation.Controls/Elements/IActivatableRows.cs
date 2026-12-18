// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Rows of text the user can open, as well as choose, such as the rows of a <see cref="ListView"/>. A layout's <c>itemList</c> takes
/// an <c>activated</c> command for an element that implements this.
/// </summary>
public interface IActivatableRows : ITextRows
{
    /// <summary>Gets the rows the user opens, by their place.</summary>
    IObservable<int> Activated { get; }
}
