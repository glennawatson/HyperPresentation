// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>How much room controls have. No one density suits everyone, so an app should let the person choose.</summary>
public enum ControlDensity
{
    /// <summary>Tight rows and bars, as desktop tools have: more of the window is content, and what belongs together stays together.</summary>
    Compact = 0,

    /// <summary>Taller rows and wider gaps, which are easier to press and to keep apart.</summary>
    Comfortable = 1,
}
