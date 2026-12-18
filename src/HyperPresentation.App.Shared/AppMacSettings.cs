// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What applies on macOS only.</summary>
[DebuggerDisplay("AppMacSettings: {BundleIdentifier}")]
public sealed class AppMacSettings
{
    /// <summary>Gets or sets the name used in place of <see cref="AppDescription.Name"/>, or empty.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets or sets the bundle identifier used in place of <see cref="AppDescription.Id"/>, or empty.</summary>
    public string BundleIdentifier { get; init; } = string.Empty;

    /// <summary>Gets or sets the store category, such as <c>public.app-category.productivity</c>, or empty.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Gets or sets the oldest macOS version the app runs on, or empty.</summary>
    public string MinimumSystemVersion { get; init; } = string.Empty;

    /// <summary>Gets or sets what is shown when each permission is asked for.</summary>
    public AppUsage[] UsageDescriptions { get; init; } = [];
}
