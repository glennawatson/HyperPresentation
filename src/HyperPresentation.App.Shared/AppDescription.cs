// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What <c>app.ui.json</c> says about an app, with anything it leaves out given its default.</summary>
[DebuggerDisplay("AppDescription: {Id} {Version}")]
public sealed record AppDescription
{
    /// <summary>Gets or sets the name people see.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets or sets the reverse domain name that identifies the app to every system.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets or sets the version, of two to four numbers.</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>Gets or sets who publishes the app.</summary>
    public string Publisher { get; init; } = string.Empty;

    /// <summary>Gets or sets a short line saying what the app does.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Gets or sets the copyright line.</summary>
    public string Copyright { get; init; } = string.Empty;

    /// <summary>Gets or sets the picture the icons are made from, relative to the file, or empty.</summary>
    public string Icon { get; init; } = string.Empty;

    /// <summary>Gets or sets the languages the app has text for, as BCP 47 tags, the first being its own.</summary>
    public string[] Languages { get; init; } = [];

    /// <summary>Gets or sets the kinds of file the app opens.</summary>
    public AppFileType[] FileTypes { get; init; } = [];

    /// <summary>Gets or sets the link schemes the app opens.</summary>
    public AppLink[] Links { get; init; } = [];

    /// <summary>Gets or sets a value indicating whether a second launch is handed to the running app.</summary>
    public bool SingleInstance { get; init; }

    /// <summary>Gets or sets the layout of the main window, relative to the file, or empty.</summary>
    public string MainLayout { get; init; } = string.Empty;

    /// <summary>Gets or sets the full name of the app class the user writes the other half of, or empty to generate none.</summary>
    public string Class { get; init; } = string.Empty;

    /// <summary>Gets or sets how the main window opens.</summary>
    public AppWindowSize Window { get; init; } = new(0, 0, 0, 0);

    /// <summary>Gets or sets the theme: <c>system</c>, <c>light</c>, <c>dark</c>, <c>highContrast</c> or <c>highContrastDark</c>.</summary>
    public string Theme { get; init; } = "system";

    /// <summary>Gets or sets how much room controls have: <c>compact</c> or <c>comfortable</c>.</summary>
    public string Density { get; init; } = "compact";

    /// <summary>Gets or sets the interface text size in points, or 0 for the usual size.</summary>
    public int TextSize { get; init; }

    /// <summary>Gets or sets what the app changes about the built-in themes.</summary>
    public AppTheme[] Themes { get; init; } = [];

    /// <summary>Gets or sets the things the app asks the system to let it use.</summary>
    public string[] Permissions { get; init; } = [];

    /// <summary>Gets or sets what applies on Windows only.</summary>
    public AppWindowsSettings Windows { get; init; } = new();

    /// <summary>Gets or sets what applies on Linux only.</summary>
    public AppLinuxSettings Linux { get; init; } = new();

    /// <summary>Gets or sets what applies on macOS only.</summary>
    public AppMacSettings MacOS { get; init; } = new();
}
