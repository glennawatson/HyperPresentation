// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A raised box that holds one thing's details together, such as a recent document's name and date, on the view's own background.</summary>
[DebuggerDisplay("Card {Name}: {Children.Count} children")]
public sealed class Card : Panel
{
    /// <summary>Initializes a new instance of the <see cref="Card"/> class.</summary>
    public Card()
        : base(Orientation.Vertical)
    {
    }
}
