// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A menu of items and separators shown where it is asked for, such as under the pointer for a right click, with <see cref="ElementHost.ShowMenu"/>.</summary>
[DebuggerDisplay("Menu {Name}: {Children.Count} items")]
public sealed class Menu : Panel
{
    /// <summary>Initializes a new instance of the <see cref="Menu"/> class.</summary>
    public Menu()
        : base(Orientation.Vertical)
    {
    }
}
