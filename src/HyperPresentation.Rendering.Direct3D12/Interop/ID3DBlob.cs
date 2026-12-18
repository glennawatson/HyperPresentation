// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3DBlob</c> interface, a block of bytes such as a serialised root signature or an error text. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("8BA5FB08-5195-40E2-AC58-0D989C3A0102")]
public partial interface ID3DBlob
{
    /// <summary>Gets the address of the first byte.</summary>
    /// <returns>The address.</returns>
    [PreserveSig]
    nint BufferPointer();

    /// <summary>Gets the size of the block.</summary>
    /// <returns>The size in bytes.</returns>
    [PreserveSig]
    nuint BufferSize();
}
