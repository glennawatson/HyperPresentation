// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Conventions;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A dialog's buttons, at the right of their row and all as wide as the widest. The default button goes where the platform puts it:
/// first on Windows and KDE, last on macOS and GNOME, so an app lists its buttons once and each platform reads them as its own.
/// </summary>
[DebuggerDisplay("DialogButtons {Name}: {Children.Count} buttons")]
public sealed class DialogButtons : Panel
{
    /// <summary>Initializes a new instance of the <see cref="DialogButtons"/> class in the running platform's order.</summary>
    public DialogButtons()
        : base(Orientation.Horizontal)
    {
    }

    /// <summary>Gets or sets where the default button goes.</summary>
    public DialogButtonOrder Order
    {
        get;
        set => SetLayout(ref field, value);
    } = InputConventions.Current.ButtonOrder;
}
