// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// An Objective-C object this code does not own: one a call returned autoreleased, one another object keeps, or one held through an
/// <see cref="ObjectiveCReference"/>. It is only good while its owner keeps it.
/// </summary>
[DebuggerDisplay("ObjectiveCObject: {_pointer}")]
public readonly record struct ObjectiveCObject
{
    /// <summary>The object's address, or 0 for <c>nil</c>.</summary>
    private readonly nint _pointer;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCObject"/> struct.</summary>
    /// <param name="pointer">The object's address, or 0 for <c>nil</c>.</param>
    public ObjectiveCObject(nint pointer) => _pointer = pointer;

    /// <summary>Gets <c>nil</c>, which every message to returns 0.</summary>
    public static ObjectiveCObject None => default;

    /// <summary>Gets a value indicating whether this is <c>nil</c>.</summary>
    public bool IsNone => _pointer == 0;

    /// <summary>Gets the object's address, to pass to a native call that takes the object.</summary>
    /// <returns>The address, or 0 for <c>nil</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToPointer() => _pointer;
}
