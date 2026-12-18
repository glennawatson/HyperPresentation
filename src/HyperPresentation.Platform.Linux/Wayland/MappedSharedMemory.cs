// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.MemoryMappedFiles;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>A file mapped into memory, giving out its bytes as spans.</summary>
/// <remarks>
/// Part of the native layer: it is internal because it holds the raw address of the mapped view, which outside code must never touch.
/// <see cref="WaylandShmPool"/> is the public type above it. It stays unsafe because <see cref="System.Runtime.InteropServices.SafeBuffer"/> has no
/// span accessor on net10.0 or net11.0 (checked by compiling a call to <c>AsSpan</c>), so a span over the mapped view can only be made from
/// the pointer that <c>AcquirePointer</c> gives.
/// </remarks>
internal sealed unsafe class MappedSharedMemory : IDisposable
{
    /// <summary>The mapping.</summary>
    private readonly MemoryMappedFile _map;

    /// <summary>The mapped view.</summary>
    private readonly MemoryMappedViewAccessor _view;

    /// <summary>The start of the mapped memory.</summary>
    private readonly byte* _base;

    /// <summary>The length of the mapping in bytes.</summary>
    private readonly int _length;

    /// <summary>Initializes a new instance of the <see cref="MappedSharedMemory"/> class.</summary>
    /// <param name="file">The file to map. The caller keeps ownership of it.</param>
    /// <param name="length">The bytes to map.</param>
    public MappedSharedMemory(SafeFileHandle file, int length)
    {
        _length = length;
        _map = MemoryMappedFile.CreateFromFile(file, null, length, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, leaveOpen: true);
        _view = _map.CreateViewAccessor(0, length, MemoryMappedFileAccess.ReadWrite);

        byte* pointer = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
        _base = pointer;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _map.Dispose();
    }

    /// <summary>Gets a range of the mapped bytes.</summary>
    /// <param name="offset">The first byte.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The bytes, valid until the mapping is disposed.</returns>
    internal Span<byte> Slice(int offset, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)offset + length, _length);
        return new(_base + offset, length);
    }
}
