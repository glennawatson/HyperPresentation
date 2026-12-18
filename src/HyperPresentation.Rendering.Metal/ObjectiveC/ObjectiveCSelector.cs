// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>An Objective-C selector, the name of a method that the runtime keeps unique for the life of the process.</summary>
[DebuggerDisplay("ObjectiveCSelector: {_pointer}")]
public readonly record struct ObjectiveCSelector
{
    /// <summary>The selector's address.</summary>
    private readonly nint _pointer;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCSelector"/> struct.</summary>
    /// <param name="pointer">The selector's address, as <c>sel_registerName</c> returned it.</param>
    public ObjectiveCSelector(nint pointer) => _pointer = pointer;

    /// <summary>Registers a selector name with the runtime, or finds the one already registered. Callers register once and keep the result.</summary>
    /// <param name="name">The name in UTF-8 without a terminator, such as <c>"commit"u8</c>.</param>
    /// <returns>The selector.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or is too long.</exception>
    public static ObjectiveCSelector Register(ReadOnlySpan<byte> name) =>
        new(NativeMethods.RegisterSelector(ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes])));

    /// <summary>Gets the selector's address, to pass to a native call that takes the selector.</summary>
    /// <returns>The address.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToPointer() => _pointer;
}
