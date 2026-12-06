// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A panel that lays its children out start to end.</summary>
[DebuggerDisplay("Row {Name}: {Children.Count} children")]
public sealed class Row : Panel
{
    /// <summary>Initializes a new instance of the <see cref="Row"/> class.</summary>
    public Row()
        : base(Orientation.Horizontal)
    {
    }
}
