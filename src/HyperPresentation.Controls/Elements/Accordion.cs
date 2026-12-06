// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A column of <see cref="Expander"/> sections of which only one is open at a time: opening one closes the one that was open, so the column stays short.</summary>
[DebuggerDisplay("Accordion {Name}: {Children.Count} sections")]
public sealed class Accordion : Panel
{
    /// <summary>Initializes a new instance of the <see cref="Accordion"/> class.</summary>
    public Accordion()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Closes every open section but one, as the user opening it does, and signals each that closes.</summary>
    /// <param name="opened">The section left open.</param>
    internal void CloseOthers(Expander opened)
    {
        foreach (var child in Children)
        {
            if (child is Expander { IsExpanded: true } other && other != opened)
            {
                other.Expand(false);
            }
        }
    }
}
