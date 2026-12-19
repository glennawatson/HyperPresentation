// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HResult = HyperPresentation.Rendering.Direct3D12.Interop.HResult;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>Makes the parts of the drawing pipeline.</summary>
internal static class Direct3D12PipelineParts
{
    /// <summary>Lets go of a held object and then makes its replacement. A failure to make it leaves nothing held.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <typeparam name="TState">The type of what making it needs.</typeparam>
    /// <param name="held">The held object, which may be nothing after an earlier failure.</param>
    /// <param name="state">What making it needs.</param>
    /// <param name="make">Makes the replacement.</param>
    /// <remarks>Internal: a test gives it a stand-in that fails, which Direct3D 12 only does when it is out of memory.</remarks>
    internal static void Replace<T, TState>(ref T? held, TState state, Func<TState, T> make)
        where T : class, IDisposable
    {
        Interlocked.Exchange(ref held, null)?.Dispose();
        held = make(state);
    }

    /// <summary>Serialises a root signature description into the blob Direct3D 12 makes a root signature from.</summary>
    /// <param name="description">The description.</param>
    /// <param name="version">The root signature version of the description.</param>
    /// <returns>The ID3DBlob, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">The serialiser rejected the description. The message carries the serialiser's own text.</exception>
    /// <remarks>Internal: it takes the native description structure.</remarks>
    internal static Direct3DInterface<ID3DBlob> Serialise(in RootSignatureDescription description, uint version)
    {
        // The serialiser writes the error blob only when it fails, and may leave the blob empty then.
        var serialised = NativeMethods.SerializeRootSignature(in description, version, out var blob, out var error);
        var detail = string.Empty;
        if (error != 0)
        {
            using var errorBlob = new Direct3DInterface<ID3DBlob>(new(error, ownsHandle: true));
            detail = BlobText.Read(errorBlob.Value);
        }

        var blobOwner = new Direct3DObjectHandle(blob, ownsHandle: true);
        if (serialised < 0)
        {
            blobOwner.Dispose();
        }

        HResult.Check(serialised, "serialise the root signature", detail);
        return new(blobOwner);
    }

    /// <summary>Gets the address of static data.</summary>
    /// <param name="data">A UTF-8 literal or a static array property, whose bytes sit in the assembly image.</param>
    /// <returns>The address of the first byte.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ulong StaticAddress(ReadOnlySpan<byte> data) => (ulong)Unsafe.ByteOffset(ref Unsafe.NullRef<byte>(), ref MemoryMarshal.GetReference(data));

    /// <summary>Gets the address of an element of an array that is pinned for the life of the array.</summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="pinned">An array made pinned, which the caller keeps alive while the address is used.</param>
    /// <param name="index">The index of the element.</param>
    /// <returns>The address of the element.</returns>
    internal static ulong PinnedAddress<T>(T[] pinned, int index) => (ulong)Marshal.UnsafeAddrOfPinnedArrayElement(pinned, index);
}
