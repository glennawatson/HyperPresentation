// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Takes and gives back holds on Core Foundation and Core Graphics objects with <c>CFRetain</c> and <c>CFRelease</c>, which work on
/// every such object whether or not it is bridged to an Objective-C class. A window keeps one, so a frame allocates nothing.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public sealed class CoreFoundationReleaser : IHandleReleaser, IObjectiveCHolds
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Retain(nint handle) => _ = NativeMethods.Retain(handle);

    /// <inheritdoc cref="IHandleReleaser.Release"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(nint handle) => NativeMethods.Release(handle);
}
