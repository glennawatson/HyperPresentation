// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12CommandQueue</c> interface, which runs command lists on the GPU. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("0EC870A6-5D7E-4C22-8CFC-5BAAE07616ED")]
public partial interface ID3D12CommandQueue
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

    /// <summary>Holds the slot of <c>UpdateTileMappings</c>. It is never called.</summary>
    void UpdateTileMappings();

    /// <summary>Holds the slot of <c>CopyTileMappings</c>. It is never called.</summary>
    void CopyTileMappings();

    /// <summary>Runs closed command lists.</summary>
    /// <param name="count">The number of lists.</param>
    /// <param name="lists">The first of the ID3D12CommandList pointers.</param>
    [PreserveSig]
    void ExecuteCommandLists(uint count, in nint lists);

    /// <summary>Holds the slot of <c>SetMarker</c>. It is never called.</summary>
    void SetMarker();

    /// <summary>Holds the slot of <c>BeginEvent</c>. It is never called.</summary>
    void BeginEvent();

    /// <summary>Holds the slot of <c>EndEvent</c>. It is never called.</summary>
    void EndEvent();

    /// <summary>Sets a fence to a value once the queue reaches this point.</summary>
    /// <param name="fence">The ID3D12Fence.</param>
    /// <param name="value">The value the fence takes.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Signal(nint fence, ulong value);

    /// <summary>Holds the slot of <c>Wait</c>. It is never called.</summary>
    void Wait();

    /// <summary>Holds the slot of <c>GetTimestampFrequency</c>. It is never called.</summary>
    void GetTimestampFrequency();

    /// <summary>Holds the slot of <c>GetClockCalibration</c>. It is never called.</summary>
    void GetClockCalibration();

    /// <summary>Holds the slot of <c>GetDesc</c>. It is never called.</summary>
    void GetDesc();
}
