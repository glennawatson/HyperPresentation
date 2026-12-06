// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window with a menu bar of every kind of row, and the parts of it a test reaches.</summary>
/// <param name="Window">The window's tree.</param>
/// <param name="Bar">The menu bar.</param>
/// <param name="File">The File title.</param>
/// <param name="ViewMenu">The View title.</param>
/// <param name="Save">The Save item.</param>
/// <param name="Off">The disabled item.</param>
/// <param name="Quit">The last item of the File menu.</param>
[DebuggerDisplay("MenuWindow")]
internal sealed record MenuWindow(Column Window, MenuBar Bar, MenuItem File, MenuItem ViewMenu, MenuItem Save, MenuItem Off, MenuItem Quit);
