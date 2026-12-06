// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window with a menu bar, and the items of it a test reaches.</summary>
/// <param name="Window">The window's tree.</param>
/// <param name="File">The File title.</param>
/// <param name="Open">The Open item.</param>
/// <param name="Save">The Save item.</param>
/// <param name="Export">The Export item, with a submenu.</param>
/// <param name="Pdf">The As PDF item of the submenu.</param>
/// <param name="ViewMenu">The View title.</param>
/// <param name="Night">The checkable Night mode item.</param>
[DebuggerDisplay("MenuParts")]
internal sealed record MenuParts(Column Window, MenuItem File, MenuItem Open, MenuItem Save, MenuItem Export, MenuItem Pdf, MenuItem ViewMenu, MenuItem Night);
