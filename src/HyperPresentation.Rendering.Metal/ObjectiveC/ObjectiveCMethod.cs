// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>A method to add to a class made at run time: its selector, the native function that runs it and its type encoding.</summary>
[DebuggerDisplay("ObjectiveCMethod: {Types}")]
public readonly record struct ObjectiveCMethod
{
    /// <summary>The address of the function, such as an <c>UnmanagedCallersOnly</c> method's.</summary>
    private readonly nint _implementation;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCMethod"/> struct.</summary>
    /// <param name="selector">The method's selector.</param>
    /// <param name="implementation">The address of the function, which takes the object and the selector before the method's arguments.</param>
    /// <param name="types">The type encoding, such as <c>v@:@</c> for a method that takes an object and returns nothing.</param>
    public ObjectiveCMethod(ObjectiveCSelector selector, nint implementation, string types)
    {
        ArgumentException.ThrowIfNullOrEmpty(types);
        Selector = selector;
        _implementation = implementation;
        Types = types;
    }

    /// <summary>Gets the method's selector.</summary>
    public ObjectiveCSelector Selector { get; }

    /// <summary>Gets the type encoding, in ASCII.</summary>
    public string Types { get; }

    /// <summary>Gets the address of the function that runs the method.</summary>
    /// <returns>The address.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToImplementationPointer() => _implementation;
}
