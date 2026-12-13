// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A column of <see cref="Expander"/> sections of which only one is open at a time: opening one closes the one that was open, so the column stays short.</summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("Accordion {Name}: {Children.Count} sections")]
public sealed partial class Accordion
{
    /// <summary>Closes every open section but one, as the user opening it does, and signals each that closes.</summary>
    /// <param name="opened">The section left open.</param>
    public void CloseOthers(Expander opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        foreach (var child in Children)
        {
            if (child is Expander { IsExpanded: true } other && other != opened)
            {
                other.Expand(false);
            }
        }
    }
}
