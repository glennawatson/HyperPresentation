// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The atoms a window uses to ask the window manager for a state, and to read the states it has. Each is a round trip to the X server, so they are interned once.</summary>
/// <param name="State">The property that holds the states the window manager has put on a window.</param>
/// <param name="MaximizedHorizontal">The state of a window that fills the screen's width.</param>
/// <param name="MaximizedVertical">The state of a window that fills the screen's height.</param>
/// <param name="FullScreen">The state of a window that fills the whole screen.</param>
/// <param name="ActiveWindow">The message that makes a window the active one.</param>
/// <param name="Hidden">The state of a window that is not shown, as when it is minimised.</param>
[DebuggerDisplay("X11StateAtoms")]
public readonly record struct X11StateAtoms(long State, long MaximizedHorizontal, long MaximizedVertical, long FullScreen, long ActiveWindow, long Hidden);
