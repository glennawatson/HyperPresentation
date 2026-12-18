// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A dialog's buttons, at the right of their row and all as wide as the widest. The default button goes where the platform puts it:
/// first on Windows and KDE, last on macOS and GNOME, so an app lists its buttons once and each platform reads them as its own.
/// </summary>
[DebuggerDisplay("DialogButtons {Name}: {Children.Count} buttons")]
public sealed partial class DialogButtons : IGenerated, IHorizontal
{
    /// <summary>The order the app chose, or nothing to follow the platform of the window the buttons are in.</summary>
    private DialogButtonOrder? _chosen;

    /// <summary>Gets or sets where the default button goes; unset, where the window's platform puts it.</summary>
    public DialogButtonOrder Order
    {
        get => _chosen ?? (ElementChanges.Owner(this)?.Conventions ?? InputConventions.Gnome).ButtonOrder;
        set => SetLayout(ref _chosen, value);
    }
}
