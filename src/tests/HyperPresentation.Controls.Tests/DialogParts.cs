// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window and a dialog, and the controls of them a test reaches.</summary>
/// <param name="Window">The window's tree.</param>
/// <param name="WindowSave">The window's default button.</param>
/// <param name="Dialog">The dialog.</param>
/// <param name="Name">The dialog's text field.</param>
/// <param name="Rename">The dialog's default button.</param>
[DebuggerDisplay("DialogParts")]
internal sealed record DialogParts(Column Window, Button WindowSave, Dialog Dialog, TextField Name, Button Rename);
