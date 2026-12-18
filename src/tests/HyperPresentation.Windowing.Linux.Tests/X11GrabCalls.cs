// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Holds the Xlib calls that grab a whole server, which only a test makes.</summary>
internal static partial class X11GrabCalls
{
    /// <summary>The calls.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Stops the server serving other clients.</summary>
        /// <param name="display">The display.</param>
        /// <returns>Unused.</returns>
        [LibraryImport("libX11.so.6")]
        internal static partial int XGrabServer(nint display);

        /// <summary>Lets the server serve everyone again.</summary>
        /// <param name="display">The display.</param>
        /// <returns>Unused.</returns>
        [LibraryImport("libX11.so.6")]
        internal static partial int XUngrabServer(nint display);
    }
}
