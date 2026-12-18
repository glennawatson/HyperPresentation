// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>Reads the text in a blob, such as the error a serialiser or compiler writes.</summary>
public static class BlobText
{
    /// <summary>Reads the text in a blob.</summary>
    /// <param name="blob">The ID3DBlob, or <see langword="null"/>.</param>
    /// <returns>The text without trailing white space and terminators, or an empty string for no blob.</returns>
    public static string Read(ID3DBlob? blob)
    {
        if (blob is null)
        {
            return string.Empty;
        }

        var size = (int)blob.BufferSize();
        return ReadAt(blob.BufferPointer(), size);
    }

    /// <summary>Reads UTF-8 text that may end with terminators.</summary>
    /// <param name="bytes">The bytes of the text.</param>
    /// <returns>The text without trailing white space and terminators.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Of(ReadOnlySpan<byte> bytes) => Encoding.UTF8.GetString(bytes).TrimEnd('\0', '\r', '\n', ' ');

    /// <summary>Reads the text at an address, such as a blob's bytes.</summary>
    /// <param name="pointer">The address of the bytes.</param>
    /// <param name="size">The number of bytes. With none, the address is not read.</param>
    /// <returns>The text without trailing white space and terminators.</returns>
    /// <remarks>Internal so the tests can read their own bytes, as no real blob is empty.</remarks>
    internal static string ReadAt(nint pointer, int size) => size == 0 ? string.Empty : Of(MappedMemory.AsSpan((ulong)pointer, size, "read a blob"));
}
