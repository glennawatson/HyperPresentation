// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// The pointer field of a class made at run time that holds a <see cref="GCHandle{T}"/> of <see cref="object"/> to the managed object an instance reports to,
/// so a callback or an event that carries only the native object finds its owner without a static table. The field starts at 0, which
/// means no owner, and <see cref="Detach"/> sets it back to 0 and frees the handle, after which late callbacks find no owner.
/// </summary>
[DebuggerDisplay("ObjectiveCOwnerField: offset {_offset}")]
public readonly record struct ObjectiveCOwnerField
{
    /// <summary>The field's byte offset from the start of an instance.</summary>
    private readonly int _offset;

    /// <summary>Initializes a new instance of the <see cref="ObjectiveCOwnerField"/> struct.</summary>
    /// <param name="offset">The field's byte offset from the start of an instance, from <see cref="ObjectiveCClass.FieldOffset"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The offset is negative, as it is for a field the class does not have.</exception>
    public ObjectiveCOwnerField(nint offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        _offset = checked((int)offset);
    }

    /// <summary>Points an instance at its owner. An instance that already has one is detached from it first.</summary>
    /// <param name="instance">The instance, of the class the field belongs to.</param>
    /// <param name="owner">The owner, which stays alive until <see cref="Detach"/>.</param>
    public void Attach(ObjectiveCObject instance, object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Detach(instance);
        Marshal.WriteIntPtr(instance.ToPointer(), _offset, GCHandle<object>.ToIntPtr(new(owner)));
    }

    /// <summary>Finds an instance's owner.</summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The owner, or <see langword="null"/> when it has none.</returns>
    public object? OwnerOf(ObjectiveCObject instance)
    {
        var held = instance.IsNone ? 0 : Marshal.ReadIntPtr(instance.ToPointer(), _offset);
        return held == 0 ? null : GCHandle<object>.FromIntPtr(held).Target;
    }

    /// <summary>Lets go of an instance's owner, once.</summary>
    /// <param name="instance">The instance.</param>
    public void Detach(ObjectiveCObject instance)
    {
        var held = instance.IsNone ? 0 : Marshal.ReadIntPtr(instance.ToPointer(), _offset);
        if (held == 0)
        {
            return;
        }

        Marshal.WriteIntPtr(instance.ToPointer(), _offset, 0);
        GCHandle<object>.FromIntPtr(held).Dispose();
    }
}
