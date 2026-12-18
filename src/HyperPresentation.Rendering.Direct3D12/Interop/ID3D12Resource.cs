// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12Resource</c> interface, which is a buffer or a texture. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("696442BE-A72E-4059-BC79-5B5C98040FAD")]
public partial interface ID3D12Resource
{
    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Holds the slot of <c>SetName</c>. It is never called.</summary>
    void SetName();

    /// <summary>Holds the slot of <c>GetDevice</c>. It is never called.</summary>
    void GetDevice();

    /// <summary>Maps a subresource so the CPU can read or write it.</summary>
    /// <param name="subresource">The subresource.</param>
    /// <param name="readRange">The bytes the CPU may read, where an empty range tells Direct3D 12 that it reads nothing.</param>
    /// <param name="data">Receives the first byte of the memory.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Map(uint subresource, in MemoryRange readRange, out nint data);

    /// <summary>Unmaps a subresource.</summary>
    /// <param name="subresource">The subresource.</param>
    /// <param name="writtenRange">The bytes the CPU wrote.</param>
    [PreserveSig]
    void Unmap(uint subresource, in MemoryRange writtenRange);

    /// <summary>Holds the slot of <c>GetDesc</c>. It is never called.</summary>
    void GetDesc();

    /// <summary>Gets the address shaders and the input assembler use.</summary>
    /// <returns>The GPU address.</returns>
    [PreserveSig]
    ulong GpuVirtualAddress();

    /// <summary>Holds the slot of <c>WriteToSubresource</c>. It is never called.</summary>
    void WriteToSubresource();

    /// <summary>Holds the slot of <c>ReadFromSubresource</c>. It is never called.</summary>
    void ReadFromSubresource();

    /// <summary>Holds the slot of <c>GetHeapProperties</c>. It is never called.</summary>
    void GetHeapProperties();
}
