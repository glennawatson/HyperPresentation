// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The Win32 TRACKMOUSEEVENT request.</summary>
/// <remarks>Internal: it only mirrors the operating system structure's layout for one native call.</remarks>
[StructLayout(LayoutKind.Sequential)]
[SupportedOSPlatform("windows")]
internal readonly record struct TrackMouseRequest
{
    /// <summary>Initializes a new instance of the <see cref="TrackMouseRequest"/> struct for the next pointer exit.</summary>
    /// <param name="window">The client window.</param>
    internal TrackMouseRequest(nint window)
    {
        Size = (uint)Unsafe.SizeOf<TrackMouseRequest>();
        Flags = 0x02;
        Window = window;
    }

    /// <summary>Gets the native structure size.</summary>
    internal uint Size { get; }

    /// <summary>Gets the requested notifications.</summary>
    internal uint Flags { get; }

    /// <summary>Gets the client window handle.</summary>
    internal nint Window { get; }

    /// <summary>Gets the hover timeout, unused for leave notifications.</summary>
    internal uint HoverTime { get; }
}
