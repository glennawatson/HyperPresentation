// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>What a Cocoa pointer event changes: a button going down or up, the pointer moving, or nothing the app uses.</summary>
/// <param name="Kind">The window event it becomes: a press, a release, a move, or none.</param>
/// <param name="Button">The button pressed or released; none for a move.</param>
[DebuggerDisplay("CocoaPointerChange {Kind} {Button}")]
[SupportedOSPlatform("macos26.0")]
public readonly record struct CocoaPointerChange(WindowEventKind Kind, PointerButtons Button);
