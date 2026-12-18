// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12Fence</c> interface, which tells the CPU how far the GPU has got. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("0A753DCF-C4D8-4B91-ADF6-BE5A60D95A76")]
public partial interface ID3D12Fence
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

    /// <summary>Gets the last value the queue reached.</summary>
    /// <returns>The value.</returns>
    [PreserveSig]
    ulong CompletedValue();

    /// <summary>Sets an event when the fence reaches a value.</summary>
    /// <param name="value">The value to wait for.</param>
    /// <param name="signal">The event handle.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int SetEventOnCompletion(ulong value, nint signal);

    /// <summary>Holds the slot of <c>Signal</c>. It is never called.</summary>
    void Signal();
}
