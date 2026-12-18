// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// An Objective-C class: the receiver of class methods such as <c>alloc</c>, and, for a class made at run time, the place its methods and
/// fields are added before it is registered. The runtime keeps every class for the life of the process, so a class made here is made
/// once and found by name after that.
/// </summary>
[DebuggerDisplay("ObjectiveCClass: {_pointer}")]
public readonly record struct ObjectiveCClass
{
    /// <summary>The size of a pointer field.</summary>
    private const nuint PointerBytes = 8;

    /// <summary>The base 2 logarithm of a pointer field's alignment: 8 bytes.</summary>
    private const byte PointerAlignment = 3;

    /// <summary>The class's address, or 0 for none.</summary>
    private readonly nint _pointer;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCClass"/> struct.</summary>
    /// <param name="pointer">The class's address, or 0 for none.</param>
    public ObjectiveCClass(nint pointer) => _pointer = pointer;

    /// <summary>Gets a value indicating whether there is no class.</summary>
    public bool IsNone => _pointer == 0;

    /// <summary>Gets the class as an object, the receiver of its class methods.</summary>
    public ObjectiveCObject AsObject => new(_pointer);

    /// <summary>Finds a loaded class by name.</summary>
    /// <param name="name">The name in UTF-8 without a terminator, such as <c>"NSWindow"u8</c>.</param>
    /// <returns>The class, or none when no loaded framework has a class of that name.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or is too long.</exception>
    public static ObjectiveCClass Lookup(ReadOnlySpan<byte> name) =>
        new(NativeMethods.GetClass(ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes])));

    /// <summary>Starts a new class, to which methods and fields are added before <see cref="Register"/>.</summary>
    /// <param name="superclass">The class it derives from.</param>
    /// <param name="name">The new class's name in UTF-8 without a terminator.</param>
    /// <returns>The class, or none when a class of that name exists.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or is too long.</exception>
    public static ObjectiveCClass Allocate(ObjectiveCClass superclass, ReadOnlySpan<byte> name) =>
        new(NativeMethods.AllocateClassPair(superclass._pointer, ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes]), 0));

    /// <summary>Gets the class's address, to pass to a native call that takes the class.</summary>
    /// <returns>The address, or 0 for none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToPointer() => _pointer;

    /// <summary>Adds a method whose body is a native function, such as an <c>UnmanagedCallersOnly</c> method's address.</summary>
    /// <param name="selector">The method's selector.</param>
    /// <param name="implementation">The function's address. It takes the object and the selector before the method's arguments.</param>
    /// <param name="types">The method's type encoding in UTF-8 without a terminator, such as <c>"v@:@"u8</c>.</param>
    /// <returns><see langword="true"/> when added; <see langword="false"/> when the class already has a method with that selector.</returns>
    /// <exception cref="ArgumentException">The type encoding is empty, holds a zero byte or is too long.</exception>
    public bool AddMethod(ObjectiveCSelector selector, nint implementation, ReadOnlySpan<byte> types) =>
        NativeMethods.AddMethod(_pointer, selector.ToPointer(), implementation, ObjectiveCNames.Terminate(types, stackalloc byte[ObjectiveCNames.MostBytes])) != 0;

    /// <summary>Adds a pointer-sized field to a class that is not registered yet.</summary>
    /// <param name="name">The field's name in UTF-8 without a terminator.</param>
    /// <returns><see langword="true"/> when added.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or is too long.</exception>
    public bool AddPointerField(ReadOnlySpan<byte> name) =>
        NativeMethods.AddField(_pointer, ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes]), PointerBytes, PointerAlignment, "^v\0"u8) != 0;

    /// <summary>Registers a class made by <see cref="Allocate"/>, after which it can make instances and takes no more fields.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Register() => NativeMethods.RegisterClassPair(_pointer);

    /// <summary>Finds a field by name.</summary>
    /// <param name="name">The field's name in UTF-8 without a terminator.</param>
    /// <returns>The field's byte offset from the start of an instance, or -1 when the class has no such field.</returns>
    /// <exception cref="ArgumentException">The name is empty, holds a zero byte or is too long.</exception>
    public nint FieldOffset(ReadOnlySpan<byte> name)
    {
        var field = NativeMethods.GetField(_pointer, ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes]));
        return field == 0 ? -1 : NativeMethods.FieldOffset(field);
    }
}
