// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>
/// Makes the Metal objects the backend keeps and moves pixels in and out of textures, each through one typed message. Every
/// <c>new</c> method returns an object the caller owns, so each result is adopted; a descriptor made with a class method is
/// autoreleased and only used inside the caller's pool.
/// </summary>
public static class MetalObjects
{
    /// <summary>The colour attachment every pass and pipeline uses.</summary>
    private const nuint FirstAttachment = 0;

    /// <summary>The first mipmap level, the only one the backend's textures have.</summary>
    private const nuint FirstLevel = 0;

    /// <summary>The bytes per pixel of BGRA.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Makes a device on the machine's preferred GPU.</summary>
    /// <param name="holds">Gives the device back.</param>
    /// <returns>The device, or <see langword="null"/> when the machine has no GPU Metal can use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCReference? CreateSystemDefaultDevice(IObjectiveCHolds holds) =>
        ObjectiveCReference.Adopt(holds, NativeMethods.CreateSystemDefaultDevice());

    /// <summary>Makes an object with <c>alloc</c> and <c>init</c>.</summary>
    /// <param name="holds">Gives the object back.</param>
    /// <param name="type">The class.</param>
    /// <returns>The object, or <see langword="null"/> when the class made none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCReference? New(IObjectiveCHolds holds, ObjectiveCClass type) =>
        ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(ObjectiveCMessages.Send(type.AsObject, Selectors.Alloc), Selectors.Init).ToPointer());

    /// <summary>Gets the first colour attachment of a render pass or pipeline descriptor, which the descriptor keeps.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The attachment.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject FirstColorAttachment(ObjectiveCObject descriptor) =>
        ObjectiveCMessages.Send(ObjectiveCMessages.Send(descriptor, Selectors.ColorAttachments), Selectors.ObjectAtIndexedSubscript, FirstAttachment);

    /// <summary>Makes a BGRA texture.</summary>
    /// <param name="holds">Gives the texture back.</param>
    /// <param name="device">The GPU.</param>
    /// <param name="classes">The Metal classes.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="usage">How the texture is used.</param>
    /// <returns>The texture, or <see langword="null"/> when Metal made none.</returns>
    public static ObjectiveCReference? CreateTexture(IObjectiveCHolds holds, ObjectiveCObject device, MetalClasses classes, int width, int height, MetalTextureUsage usage)
    {
        ArgumentNullException.ThrowIfNull(classes);
        var descriptor = new ObjectiveCObject(NativeMethods.SendTextureDescriptor(
            classes.TextureDescriptor.ToPointer(),
            Selectors.Texture2DDescriptor.ToPointer(),
            (nuint)MetalPixelFormat.Bgra8Unorm,
            (nuint)width,
            (nuint)height,
            0));
        if (usage != MetalTextureUsage.None)
        {
            ObjectiveCMessages.SendVoid(descriptor, Selectors.SetUsage, (nuint)usage);
        }

        return ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(device, Selectors.NewTexture, descriptor).ToPointer());
    }

    /// <summary>Makes a sampler that clamps at the edges, which is Metal's default.</summary>
    /// <param name="holds">Gives the sampler back.</param>
    /// <param name="device">The GPU.</param>
    /// <param name="classes">The Metal classes.</param>
    /// <param name="filter">How texels are picked.</param>
    /// <returns>The sampler state, or <see langword="null"/> when Metal made none.</returns>
    public static ObjectiveCReference? CreateSampler(IObjectiveCHolds holds, ObjectiveCObject device, MetalClasses classes, MetalSamplerFilter filter)
    {
        ArgumentNullException.ThrowIfNull(classes);
        using var descriptor = New(holds, classes.SamplerDescriptor);
        var made = ObjectiveCReference.ObjectOf(descriptor);
        ObjectiveCMessages.SendVoid(made, Selectors.SetMinFilter, (nuint)filter);
        ObjectiveCMessages.SendVoid(made, Selectors.SetMagFilter, (nuint)filter);
        return ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(device, Selectors.NewSamplerState, made).ToPointer());
    }

    /// <summary>Makes a buffer of a byte length in memory the CPU and the GPU share.</summary>
    /// <param name="holds">Gives the buffer back.</param>
    /// <param name="device">The GPU.</param>
    /// <param name="length">The length in bytes.</param>
    /// <param name="options">Where its memory lives.</param>
    /// <returns>The buffer, or <see langword="null"/> when Metal made none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCReference? CreateBuffer(IObjectiveCHolds holds, ObjectiveCObject device, nuint length, MetalResourceOptions options) =>
        ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(device, Selectors.NewBuffer, length, (nuint)options).ToPointer());

    /// <summary>Copies a buffer's worth of values into a shared buffer.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="buffer">The buffer, at least as long as the values.</param>
    /// <param name="values">The values.</param>
    public static void Write<T>(ObjectiveCObject buffer, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        if (values.IsEmpty || buffer.IsNone)
        {
            return;
        }

        var contents = ObjectiveCMessages.Send(buffer, Selectors.Contents).ToPointer();
        if (contents != 0)
        {
            values.CopyTo(MetalNativeMemory.Contents<T>(contents, values.Length));
        }
    }

    /// <summary>Copies BGRA pixels into a texture. Metal copies them before the call returns.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="region">The part of the texture to replace.</param>
    /// <param name="pixels">The pixels, at least <paramref name="bytesPerRow"/> times the region's height.</param>
    /// <param name="bytesPerRow">The bytes of one line, at least the region's width times four.</param>
    /// <exception cref="ArgumentOutOfRangeException">The pixels or the line length are too short for the region.</exception>
    public static void Replace(ObjectiveCObject texture, MetalRegion region, ReadOnlySpan<byte> pixels, nuint bytesPerRow)
    {
        CheckRoom(region, pixels.Length, bytesPerRow);
        NativeMethods.SendReplaceRegion(texture.ToPointer(), Selectors.ReplaceRegion.ToPointer(), region, FirstLevel, pixels, bytesPerRow);
    }

    /// <summary>Copies a texture's BGRA pixels into memory.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="destination">Receives the pixels, at least <paramref name="bytesPerRow"/> times the region's height.</param>
    /// <param name="bytesPerRow">The bytes of one line, at least the region's width times four.</param>
    /// <param name="region">The part of the texture to copy.</param>
    /// <exception cref="ArgumentOutOfRangeException">The destination or the line length are too short for the region.</exception>
    public static void Read(ObjectiveCObject texture, Span<byte> destination, nuint bytesPerRow, MetalRegion region)
    {
        CheckRoom(region, destination.Length, bytesPerRow);
        NativeMethods.SendGetBytes(texture.ToPointer(), Selectors.GetBytes.ToPointer(), destination, bytesPerRow, region, FirstLevel);
    }

    /// <summary>Checks that memory holds a region of BGRA lines, so Metal never reads or writes past it.</summary>
    /// <param name="region">The region.</param>
    /// <param name="bytes">The bytes of the memory.</param>
    /// <param name="bytesPerRow">The bytes of one line.</param>
    /// <exception cref="ArgumentOutOfRangeException">The memory or the line length are too short for the region.</exception>
    public static void CheckRoom(MetalRegion region, int bytes, nuint bytesPerRow)
    {
        // The products are taken in 128 bits, so a region too large for memory cannot wrap round to a small size that passes.
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);
        ArgumentOutOfRangeException.ThrowIfLessThan((UInt128)bytesPerRow, (UInt128)region.Width * BytesPerPixel);
        ArgumentOutOfRangeException.ThrowIfLessThan((UInt128)bytes, (UInt128)bytesPerRow * region.Height);
    }
}
