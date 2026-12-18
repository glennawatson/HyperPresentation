// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>The words of the application menu an operating system shows first on its menu bar, and of the Window menu it shows last, in the language shown.</summary>
/// <param name="Hide">The entry that hides the application.</param>
/// <param name="HideOthers">The entry that hides every other application.</param>
/// <param name="ShowAll">The entry that shows every application again.</param>
/// <param name="Quit">The entry that closes the application, asking first about unsaved changes.</param>
[DebuggerDisplay("NativeAppMenu: {Quit}")]
public sealed record NativeAppMenu(string Hide, string HideOthers, string ShowAll, string Quit)
{
    /// <summary>Gets the entry that shows the about panel, such as "About HyperPDF".</summary>
    public string About { get; init; } = "About";

    /// <summary>Gets the name of the submenu of the services other applications offer.</summary>
    public string Services { get; init; } = "Services";

    /// <summary>Gets the name of the menu of the application's windows, which comes after its own menus.</summary>
    public string Window { get; init; } = "Window";

    /// <summary>Gets the entry that minimizes the window to the Dock.</summary>
    public string Minimize { get; init; } = "Minimize";

    /// <summary>Gets the entry that zooms the window.</summary>
    public string Zoom { get; init; } = "Zoom";

    /// <summary>Gets the entry that brings every window of the application to the front.</summary>
    public string BringAllToFront { get; init; } = "Bring All to Front";
}
