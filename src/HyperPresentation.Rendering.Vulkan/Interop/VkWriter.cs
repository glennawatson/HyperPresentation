// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>Writes a Vulkan structure field by field into a buffer, aligning each field the way the C compiler does on 64 bit systems.</summary>
[DebuggerDisplay("VkWriter: {_position} bytes written")]
public ref struct VkWriter
{
    /// <summary>The alignment of a 32 bit field.</summary>
    private const int Align4 = 4;

    /// <summary>The alignment of a 64 bit field, and of a whole structure that holds one.</summary>
    private const int Align8 = 8;

    /// <summary>The buffer being written.</summary>
    private readonly Span<byte> _buffer;

    /// <summary>The offset of the next field.</summary>
    private int _position;

    /// <summary>Initializes a new instance of the <see cref="VkWriter"/> struct.</summary>
    /// <param name="buffer">The buffer, which is cleared first so padding is zero.</param>
    public VkWriter(Span<byte> buffer)
    {
        buffer.Clear();
        _buffer = buffer;
        _position = 0;
    }

    /// <summary>Gives the address of the first element of memory that cannot move, to write into a pointer field.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="memory">Stack memory or memory that stays pinned until the call that reads the pointer returns.</param>
    /// <returns>The address.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nint AddressOf<T>(scoped ReadOnlySpan<T> memory)
        where T : unmanaged =>
        Unsafe.ByteOffset(ref Unsafe.NullRef<T>(), ref Unsafe.AsRef(in MemoryMarshal.GetReference(memory)));

    /// <summary>Writes an unsigned 32 bit field.</summary>
    /// <param name="value">The value.</param>
    public void U32(uint value)
    {
        Align(Align4);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer[_position..], value);
        _position += Align4;
    }

    /// <summary>Writes a signed 32 bit field.</summary>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void I32(int value) => U32((uint)value);

    /// <summary>Writes a 32 bit float field.</summary>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void F32(float value) => U32(BitConverter.SingleToUInt32Bits(value));

    /// <summary>Writes an unsigned 64 bit field, such as a non-dispatchable handle or a size.</summary>
    /// <param name="value">The value.</param>
    public void U64(ulong value)
    {
        Align(Align8);
        BinaryPrimitives.WriteUInt64LittleEndian(_buffer[_position..], value);
        _position += Align8;
    }

    /// <summary>Writes a pointer field, or a dispatchable handle, which is a pointer.</summary>
    /// <param name="value">The pointer, or 0.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Pointer(nint value) => U64((ulong)value);

    /// <summary>Moves to the next multiple of an alignment.</summary>
    /// <param name="alignment">The alignment.</param>
    private void Align(int alignment) => _position = (_position + (alignment - 1)) & ~(alignment - 1);
}
