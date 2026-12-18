// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Makes <c>NSArray</c> objects from the objects the Cocoa layer made.</summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaArrays
{
    /// <summary>Makes an autoreleased array of objects, which the array retains.</summary>
    /// <param name="objects">The objects' addresses, none of them 0.</param>
    /// <returns>The array, which lives until the caller's autorelease pool pops unless something retains it.</returns>
    public static ObjectiveCObject Of(ReadOnlySpan<nint> objects) =>
        new(NativeMethods.SendArray(
            CocoaFrameworks.Class("NSArray"u8).ToPointer(),
            CocoaSelectors.ArrayWithObjects.ToPointer(),
            objects,
            (nuint)objects.Length));
}
