// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A row of tool buttons and other controls across a window, on the header colours. Buttons that do not fit move into a menu at the
/// bar's end, or onto another row when <see cref="Wrap"/> is on.
/// </summary>
[DebuggerDisplay("ToolBar {Name}: {Children.Count} children")]
public sealed partial class ToolBar : IGenerated, IHorizontal
{
    /// <summary>Gets or sets whether commands flow to another row when the bar is too narrow, instead of into a menu.</summary>
    public bool Wrap
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets the button that opens the menu of what did not fit; empty when everything fits.</summary>
    /// <remarks>Internal: the layout's own state, which a caller could set out of step with what is on the bar.</remarks>
    internal LayoutRect More { get; set; }

    /// <summary>Gets or sets the menu of what did not fit, made when it opens.</summary>
    /// <remarks>Internal: it belongs to the bar, which disposes it.</remarks>
    internal Menu? MoreMenu { get; set; }

    /// <summary>Lets go of the menu once the bar is disposed.</summary>
    private void Release()
    {
        MoreMenu?.Dispose();
        MoreMenu = null;
    }
}
