// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Owns one hold on an Objective-C object and gives it back exactly once, when disposed or, failing that, when finalized. It derives
/// from <see cref="SafeHandleZeroOrMinusOneIsInvalid"/>, which the runtime requires for a handle it guards across native calls and
/// finalizes. It is for objects kept past one call; a frame's objects are held in a stack scope instead, so a frame allocates nothing.
/// </summary>
[DebuggerDisplay("ObjectiveCReference: {handle}, closed {IsClosed}")]
public sealed class ObjectiveCReference : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Gives the hold back.</summary>
    private readonly IObjectiveCHolds _holds;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCReference"/> class over an object the caller holds.</summary>
    /// <param name="holds">Gives the hold back.</param>
    /// <param name="pointer">The object, never 0.</param>
    private ObjectiveCReference(IObjectiveCHolds holds, nint pointer)
        : base(ownsHandle: true)
    {
        _holds = holds;
        SetHandle(pointer);
    }

    /// <summary>Gets the object, or none once the hold was given back.</summary>
    public ObjectiveCObject Object => IsClosed ? ObjectiveCObject.None : new(handle);

    /// <summary>Takes over the hold a call gave: the result of <c>alloc</c> and <c>init</c>, <c>new</c>, <c>copy</c> or a <c>Create</c> function.</summary>
    /// <param name="holds">Gives the hold back.</param>
    /// <param name="handle">The object, or 0 when the call made none, which is neither held nor given back.</param>
    /// <returns>The reference, or <see langword="null"/> for 0.</returns>
    public static ObjectiveCReference? Adopt(IObjectiveCHolds holds, nint handle)
    {
        ArgumentNullException.ThrowIfNull(holds);
        return handle == 0 ? null : new(holds, handle);
    }

    /// <summary>Takes a hold of its own on an object the caller does not own, such as an autoreleased result, so it outlives its pool.</summary>
    /// <param name="holds">Takes and gives back the hold.</param>
    /// <param name="handle">The object, or 0, which is neither held nor given back.</param>
    /// <returns>The reference, or <see langword="null"/> for 0.</returns>
    public static ObjectiveCReference? Keep(IObjectiveCHolds holds, nint handle)
    {
        ArgumentNullException.ThrowIfNull(holds);
        if (handle == 0)
        {
            return null;
        }

        holds.Retain(handle);
        return new(holds, handle);
    }

    /// <summary>Gets the object of a reference that may be missing.</summary>
    /// <param name="reference">The reference, or <see langword="null"/>.</param>
    /// <returns>The object, or none for a missing or released reference.</returns>
    public static ObjectiveCObject ObjectOf(ObjectiveCReference? reference) => reference?.Object ?? ObjectiveCObject.None;

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        _holds.Release(handle);
        return true;
    }
}
