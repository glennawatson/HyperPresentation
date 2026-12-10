// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.App;

/// <summary>The operating systems whose native windows an app can open.</summary>
public enum NativePlatform
{
    /// <summary>Linux and the other systems with Wayland or X11.</summary>
    Linux = 0,

    /// <summary>Windows, through Win32.</summary>
    Windows = 1,

    /// <summary>Apple's macOS, through Cocoa.</summary>
    MacOS = 2,
}
