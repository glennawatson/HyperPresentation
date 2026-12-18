// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>
/// Owns one reference to a Direct3D or DXGI COM object that the backend passes to the generated interfaces as an opaque pointer, such
/// as a texture, a view, a state or a shader, and releases the reference when it is disposed.
/// </summary>
[DebuggerDisplay("Direct3DObjectHandle: {handle}, invalid {IsInvalid}")]
public sealed class Direct3DObjectHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="Direct3DObjectHandle"/> class.</summary>
    /// <param name="pointer">The COM object a call returned, or 0 for none.</param>
    /// <param name="ownsHandle"><see langword="true"/> to release the reference when the handle is disposed; <see langword="false"/> to leave it to someone else.</param>
    public Direct3DObjectHandle(nint pointer, bool ownsHandle)
        : base(ownsHandle) => SetHandle(pointer);

    /// <summary>Gets a handle with no object, which releases nothing.</summary>
    public static Direct3DObjectHandle None { get; } = new(0, ownsHandle: false);

    /// <summary>Gets the COM pointer, to pass to the generated interfaces, which take the objects they use as opaque pointers.</summary>
    /// <returns>The pointer, or 0 when the handle holds no object. It is only good while this handle is not disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToPointer() => handle;

    /// <summary>Gives a handle, or <see cref="None"/> for no handle.</summary>
    /// <param name="handle">The handle, or <see langword="null"/>.</param>
    /// <returns>The handle to keep.</returns>
    /// <remarks>Internal so the tests can reach both answers, as a tile only misses one object of two when threads race.</remarks>
    internal static Direct3DObjectHandle OrNone(Direct3DObjectHandle? handle) => handle ?? None;

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        _ = Marshal.Release(handle);
        return true;
    }
}
