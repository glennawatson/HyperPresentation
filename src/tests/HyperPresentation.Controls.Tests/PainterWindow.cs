// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window of every kind of control, and the parts of it a test reaches.</summary>
/// <param name="Window">The window's tree.</param>
/// <param name="Tip">The button with a tool tip.</param>
/// <param name="Combo">The combo box.</param>
/// <param name="File">The File title of the menu bar.</param>
[DebuggerDisplay("PainterWindow")]
internal sealed record PainterWindow(Column Window, Button Tip, ComboBox Combo, MenuItem File);
