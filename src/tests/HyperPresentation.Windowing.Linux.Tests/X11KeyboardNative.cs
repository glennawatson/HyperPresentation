// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The Xlib call that gives the test server a key its layout does not have.</summary>
internal static partial class X11KeyboardNative
{
    /// <summary>Sets the key symbols of a run of key codes.</summary>
    /// <param name="display">The display.</param>
    /// <param name="firstCode">The first key code.</param>
    /// <param name="symbolsPerCode">The symbols each code has.</param>
    /// <param name="symbols">The symbols.</param>
    /// <param name="count">The number of key codes.</param>
    /// <returns>Unused.</returns>
    [LibraryImport("libX11.so.6")]
    internal static partial int XChangeKeyboardMapping(nint display, int firstCode, int symbolsPerCode, ReadOnlySpan<nint> symbols, int count);
}
