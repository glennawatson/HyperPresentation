// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Foundation's <c>NSRange</c>: a start and a length in UTF-16 code units.</summary>
/// <param name="Location">The start, or <see cref="NotFound"/>.</param>
/// <param name="Length">The length.</param>
/// <remarks><c>NSUInteger</c> is 64 bits on both Mac architectures.</remarks>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("CocoaRange: {Location}, {Length}")]
[SupportedOSPlatform("macos26.0")]
public readonly record struct CocoaRange(ulong Location, ulong Length)
{
    /// <summary>Gets Foundation's <c>NSNotFound</c>, the location that means there is none.</summary>
    public static ulong NotFound => long.MaxValue;

    /// <summary>Gets the range that means there is none.</summary>
    public static CocoaRange None => new(NotFound, 0);
}
