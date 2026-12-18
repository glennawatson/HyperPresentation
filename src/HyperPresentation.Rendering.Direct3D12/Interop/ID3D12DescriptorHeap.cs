// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12DescriptorHeap</c> interface, which holds descriptors. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("8EFB471D-616C-4F49-90F7-127BB763FA51")]
public partial interface ID3D12DescriptorHeap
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

    /// <summary>Holds the slot of <c>GetDesc</c>. It is never called.</summary>
    void GetDesc();

    /// <summary>Gets the CPU address of the first descriptor. Direct3D 12 returns the structure through a hidden pointer, which is the parameter, and echoes it.</summary>
    /// <param name="handle">Receives the CPU address.</param>
    /// <returns>The address of <paramref name="handle"/>, which callers ignore.</returns>
    [PreserveSig]
    nint GetCPUDescriptorHandleForHeapStart(out nuint handle);

    /// <summary>Gets the GPU address of the first descriptor of a shader visible heap. Direct3D 12 returns the structure through a hidden pointer, which is the parameter, and echoes it.</summary>
    /// <param name="handle">Receives the GPU address.</param>
    /// <returns>The address of <paramref name="handle"/>, which callers ignore.</returns>
    [PreserveSig]
    nint GetGPUDescriptorHandleForHeapStart(out ulong handle);
}
