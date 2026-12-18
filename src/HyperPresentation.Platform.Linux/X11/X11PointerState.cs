// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Where the pointer is and what it holds; a default value when the server cannot say.</summary>
/// <param name="RootX">Across the screen.</param>
/// <param name="RootY">Down the screen.</param>
/// <param name="X">Across the window.</param>
/// <param name="Y">Down the window.</param>
/// <param name="Mask">The X11 state bits of the buttons and modifiers held.</param>
[DebuggerDisplay("X11PointerState {X},{Y} {Mask}")]
internal readonly record struct X11PointerState(int RootX, int RootY, int X, int Y, uint Mask)
{
    /// <summary>Gives the state the server reported, or the default when it could not say.</summary>
    /// <param name="shown">What <c>XQueryPointer</c> returned: 0 when the pointer is on another screen than the window.</param>
    /// <param name="state">What it reported.</param>
    /// <returns>The state.</returns>
    internal static X11PointerState Of(int shown, in X11PointerState state) => shown != 0 ? state : default;
}
