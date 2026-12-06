// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A row of short facts along the foot of a window, such as the page shown or the zoom, on the header colours.</summary>
[DebuggerDisplay("StatusBar {Name}: {Children.Count} children")]
public sealed class StatusBar : Panel
{
    /// <summary>Initializes a new instance of the <see cref="StatusBar"/> class.</summary>
    public StatusBar()
        : base(Orientation.Horizontal)
    {
    }
}
