// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>
/// Owns a COM object that the backend both calls through a generated interface and passes to other calls as an opaque pointer, such
/// as a command list. Disposing it releases the interface wrapper and the pointer's reference.
/// </summary>
/// <typeparam name="T">The generated COM interface.</typeparam>
[DebuggerDisplay("Direct3DInterface<{typeof(T).Name}>: {Handle}")]
public sealed class Direct3DInterface<T> : IDisposable
    where T : class
{
    /// <summary>One once the interface is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="Direct3DInterface{T}"/> class.</summary>
    /// <param name="handle">The object, whose reference this instance takes over.</param>
    public Direct3DInterface(Direct3DObjectHandle handle)
    {
        Handle = handle;
        Direct3DComObjects.Wrap(handle.ToPointer(), out T value);
        Value = value;
    }

    /// <summary>Gets the generated interface to call the object's methods through.</summary>
    public T Value { get; }

    /// <summary>Gets the handle that owns the object's pointer.</summary>
    public Direct3DObjectHandle Handle { get; }

    /// <summary>Gets the object's pointer, to pass to calls that take the object as an argument.</summary>
    /// <returns>The pointer, which is only good while this instance is not disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint ToPointer() => Handle.ToPointer();

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Direct3DComObjects.Release(Value);
        Handle.Dispose();
    }
}
