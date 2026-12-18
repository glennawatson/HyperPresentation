// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What applies on Linux only.</summary>
[DebuggerDisplay("AppLinuxSettings: {Program}")]
public sealed class AppLinuxSettings
{
    /// <summary>Gets or sets the name used in place of <see cref="AppDescription.Name"/>, or empty.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets or sets the program the desktop entry starts, or empty for the built one.</summary>
    public string Program { get; init; } = string.Empty;

    /// <summary>Gets or sets the menu categories, as the desktop menu specification registers them.</summary>
    public string[] Categories { get; init; } = [];

    /// <summary>Gets or sets words a menu search finds the app by.</summary>
    public string[] Keywords { get; init; } = [];

    /// <summary>Gets or sets a value indicating whether the program runs in a terminal.</summary>
    public bool Terminal { get; init; }

    /// <summary>Gets or sets the SPDX id of the licence the app is released under, for the software centre.</summary>
    public string License { get; init; } = string.Empty;
}
