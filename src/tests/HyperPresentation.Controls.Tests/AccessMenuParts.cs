// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sample menu bar with access keys and the items the access key tests act on.</summary>
/// <param name="Bar">The bar.</param>
/// <param name="File">The File title.</param>
/// <param name="SaveAs">The Save As item in the File menu.</param>
/// <param name="Export">The Export item, whose shortcut is Alt and E.</param>
/// <param name="Help">The Help title.</param>
[DebuggerDisplay("AccessMenuParts")]
internal sealed record AccessMenuParts(MenuBar Bar, MenuItem File, MenuItem SaveAs, MenuItem Export, MenuItem Help);
