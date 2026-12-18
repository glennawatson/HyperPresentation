// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HResult = HyperPresentation.Rendering.Direct3D12.Interop.HResult;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>A buffer in upload memory that stays mapped, so the CPU writes into it directly and the GPU reads from it. It only grows, and only while the GPU is idle.</summary>
/// <param name="device">The device that makes the buffer.</param>
[DebuggerDisplay("Direct3D12UploadBuffer: {Capacity} bytes")]
public sealed class Direct3D12UploadBuffer(Direct3D12Device device) : IDisposable
{
    /// <summary>The smallest buffer made, in bytes.</summary>
    private const int MinimumCapacity = 64 * 1024;

    /// <summary>The ID3D12Resource, or <see langword="null"/> before the first <see cref="Ensure"/>.</summary>
    private Direct3DInterface<ID3D12Resource>? _resource;

    /// <summary>The address of the first byte of the mapped memory, or 0 while the buffer is not mapped.</summary>
    private ulong _mapped;

    /// <summary>Gets the ID3D12Resource, which is an invalid handle before the first <see cref="Ensure"/>.</summary>
    public Direct3DObjectHandle Resource => _resource?.Handle ?? Direct3DObjectHandle.None;

    /// <summary>Gets the mapped memory, which is empty before the first <see cref="Ensure"/>.</summary>
    public Span<byte> Mapped => _mapped == 0 ? default : MappedMemory.AsSpan(_mapped, Capacity, "write an upload buffer");

    /// <summary>Gets the size of the buffer in bytes.</summary>
    public int Capacity { get; private set; }

    /// <summary>Gets the GPU address of the buffer.</summary>
    /// <exception cref="InvalidOperationException">The buffer was not made yet.</exception>
    public ulong GpuAddress => (_resource ?? throw new InvalidOperationException("The upload buffer was not made yet.")).Value.GpuVirtualAddress();

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_resource is { } resource)
        {
            // The CPU wrote any of it, so the whole range is given.
            var written = new MemoryRange(0, (ulong)Capacity);
            resource.Value.Unmap(0, in written);
        }

        _resource?.Dispose();
        _resource = null;
        _mapped = 0;
        Capacity = 0;
    }

    /// <summary>Makes the buffer at least this big. A larger buffer replaces the old one, which the GPU must no longer use.</summary>
    /// <param name="bytes">The size needed.</param>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make or map the buffer, or gave no address for it.</exception>
    public void Ensure(int bytes)
    {
        if (bytes <= Capacity)
        {
            return;
        }

        var capacity = Math.Max(Math.Max(bytes, Capacity + Capacity), MinimumCapacity);
        Dispose();
        _resource = new(device.CreateUploadBuffer((ulong)capacity));
        Capacity = capacity;

        // The empty range tells Direct3D 12 that the CPU reads nothing, which spares the debug layer and the driver a pointless read back.
        var nothingRead = new MemoryRange(0, 0);
        HResult.Check(_resource.Value.Map(0, in nothingRead, out var mapped), "map an upload buffer");

        // Some translation layers map the memory and give no address, which this refuses with a message instead of a crash later.
        _ = MappedMemory.AsSpan((ulong)mapped, 0, "map an upload buffer");
        _mapped = (ulong)mapped;
    }
}
