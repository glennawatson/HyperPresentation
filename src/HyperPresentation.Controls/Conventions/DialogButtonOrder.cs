// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Conventions;

/// <summary>Where a dialog's default button goes among its buttons.</summary>
public enum DialogButtonOrder
{
    /// <summary>The default button comes first, as on Windows and KDE: OK, then Cancel.</summary>
    AffirmativeFirst = 0,

    /// <summary>The default button comes last, at the far right, as on macOS and GNOME: Cancel, then OK.</summary>
    AffirmativeLast = 1,
}
