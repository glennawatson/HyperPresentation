// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Says why a popup closed, so an editor in one can keep what was typed for a press outside it and drop it for Escape.</summary>
public enum PopupDismissal
{
    /// <summary>Code closed the popup, or the reason is not known.</summary>
    Closed = 0,

    /// <summary>The user pressed Escape, which asks to cancel.</summary>
    Escape = 1,

    /// <summary>The user pressed outside the popup, which leaves it as it was.</summary>
    OutsidePress = 2,
}
