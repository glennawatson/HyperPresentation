// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>A set of dialog buttons and the title of the one a test presses.</summary>
/// <param name="Buttons">The buttons the dialog offers.</param>
/// <param name="Title">The title of the button to press.</param>
[DebuggerDisplay("ButtonRound: {Buttons} {Title}")]
internal sealed record ButtonRound(MessageButtons Buttons, string Title);
