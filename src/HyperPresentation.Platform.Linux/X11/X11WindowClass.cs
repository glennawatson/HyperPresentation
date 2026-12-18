// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Sets a window's <c>WM_CLASS</c>, which task bars match against a desktop entry's <c>StartupWMClass</c> to group the window under its app
/// (<see href="https://x.org/releases/X11R7.6/doc/xorg-docs/specs/ICCCM/icccm.html#wm_class_property"/>).
/// </summary>
internal static class X11WindowClass
{
    /// <summary>The atom of the WM_CLASS property.</summary>
    private const nint WmClass = 67;

    /// <summary>The atom of the STRING type.</summary>
    private const nint Text = 31;

    /// <summary>The format of text, in bits for each unit.</summary>
    private const int ByteFormat = 8;

    /// <summary>Names a window's instance and class after its app.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="applicationId">The app's id.</param>
    internal static void Apply(nint display, nint window, string applicationId)
    {
        // The property holds the instance name and the class name, each ended by a zero byte.
        var names = Encoding.UTF8.GetBytes($"{applicationId}\0{applicationId}\0");
        _ = NativeMethods.XChangeProperty(display, window, WmClass, Text, ByteFormat, 0, names, names.Length);
    }
}
