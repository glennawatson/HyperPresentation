// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>A tile held as premultiplied BGRA bytes in a pooled array.</summary>
[DebuggerDisplay("CpuPixelSurface: {Width} x {Height}")]
public sealed class CpuPixelSurface : IRenderSurface
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The opacity has not been worked out since the last write.</summary>
    private const int OpacityUnknown = 0;

    /// <summary>Every pixel is fully opaque.</summary>
    private const int OpacityOpaque = 1;

    /// <summary>At least one pixel is not fully opaque.</summary>
    private const int OpacityTranslucent = 2;

    /// <summary>The pooled pixel array. It goes back to the pool when the last lease ends, which is after <see cref="Dispose"/> when a lease is still out.</summary>
    private readonly byte[] _pixels;

    /// <summary>Whether the pixels are opaque, as one of the three opacity values.</summary>
    private int _opacity;

    /// <summary>Counts the times the pixels were written or given up.</summary>
    private int _version;

    /// <summary>The number of holders of the pixels: one for the surface itself until it is disposed, and one for each lease.</summary>
    private int _leases = 1;

    /// <summary>One once the surface is disposed.</summary>
    private int _disposed;

    /// <summary>One when the pixels changed since <see cref="TakeDirty"/> was last called. A new surface counts as changed.</summary>
    private int _dirty = 1;

    /// <summary>Initializes a new instance of the <see cref="CpuPixelSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">A side is not positive, or the surface is larger than one array can hold.</exception>
    public CpuPixelSurface(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        // A surface no array can hold is refused: its size in 32 bits would wrap and rent a buffer smaller than the surface,
        // which the blits, reading by unchecked reference, would run past.
        if ((long)width * height > Array.MaxLength / BytesPerPixel)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "The surface is larger than one array can hold.");
        }

        Width = width;
        Height = height;
        _pixels = ArrayPool<byte>.Shared.Rent(Stride * height);

        // A pooled array holds whatever an earlier tile left in it, which could be another page's content, so a new surface starts clear.
        _pixels.AsSpan(0, Stride * height).Clear();
    }

    /// <inheritdoc/>
    public int Width { get; }

    /// <inheritdoc/>
    public int Height { get; }

    /// <inheritdoc/>
    public long ByteSize => (long)Stride * Height;

    /// <summary>Gets the number of bytes per scan line.</summary>
    public int Stride => Width * BytesPerPixel;

    /// <summary>Gets the shape of the pixels.</summary>
    public PixelGrid Grid => new(Width, Height, Stride);

    /// <summary>
    /// Gets a value indicating whether every pixel is fully opaque, which lets a frame copy the surface instead of blending it. The
    /// pixels are looked at once after each write, not on every frame.
    /// </summary>
    public bool IsOpaque
    {
        get
        {
            var known = Volatile.Read(ref _opacity);
            if (known == OpacityUnknown)
            {
                known = CpuBlend.IsOpaque(Pixels) ? OpacityOpaque : OpacityTranslucent;
                Volatile.Write(ref _opacity, known);
            }

            return known == OpacityOpaque;
        }
    }

    /// <summary>Gets the pixels, which are valid until the surface is disposed. Use <see cref="TryLease"/> to read them on a thread other than the one that disposes the surface.</summary>
    public ReadOnlySpan<byte> Pixels => IsGone ? throw new ObjectDisposedException(nameof(CpuPixelSurface)) : _pixels.AsSpan(0, Stride * Height);

    /// <summary>Gets a value indicating whether the pixels have been given up, so the surface can no longer be drawn.</summary>
    public bool IsGone => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets a number that changes whenever the pixels are written or given up, so a copy made of them can be told to be stale.</summary>
    public int Version => Volatile.Read(ref _version);

    /// <summary>Takes one more hold on the pixels unless nothing holds them any more.</summary>
    /// <param name="leases">The number of holders, which is 0 once the pixels went back to the pool.</param>
    /// <returns><see langword="true"/> when a hold was taken; <see langword="false"/> when the pixels are already back in the pool.</returns>
    public static bool TryTakeLease(ref int leases)
    {
        var held = Volatile.Read(ref leases);
        while (held > 0)
        {
            var seen = Interlocked.CompareExchange(ref leases, held + 1, held);
            if (seen == held)
            {
                return true;
            }

            held = seen;
        }

        return false;
    }

    /// <inheritdoc/>
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ObjectDisposedException.ThrowIf(!TryTakeLease(), this);
        bool written;
        try
        {
            written = writer(new(_pixels.AsSpan(0, Stride * Height), Width, Height, Stride), state);
        }
        finally
        {
            EndLease();
        }

        // New pixels may be transparent where the old ones were not, so the answer is worked out again when next asked for.
        Volatile.Write(ref _opacity, OpacityUnknown);
        _ = Interlocked.Increment(ref _version);
        Volatile.Write(ref _dirty, 1);
        return written;
    }

    /// <summary>Takes the dirty flag, so a backend uploads the pixels once per change.</summary>
    /// <returns><see langword="true"/> when the surface is new or was written since the last call.</returns>
    public bool TakeDirty() => Interlocked.Exchange(ref _dirty, 0) != 0;

    /// <summary>
    /// Takes a lease on the pixels. The pixels stay out of the pool until <see cref="EndLease"/>, even when another thread disposes the
    /// surface meanwhile, so a reader such as a GPU upload cannot read an array the pool has handed to another surface.
    /// </summary>
    /// <param name="pixels">Receives the pixels when the lease was given.</param>
    /// <returns><see langword="true"/> when the lease was given, which the caller must end; <see langword="false"/> when the surface is disposed.</returns>
    public bool TryLease(out ReadOnlySpan<byte> pixels)
    {
        if (TryTakeLease())
        {
            pixels = _pixels.AsSpan(0, Stride * Height);
            return true;
        }

        pixels = default;
        return false;
    }

    /// <summary>Ends a lease given by <see cref="TryLease"/>. The pixels go back to the pool when the surface is disposed and no lease is left.</summary>
    public void EndLease()
    {
        if (Interlocked.Decrement(ref _leases) == 0)
        {
            ArrayPool<byte>.Shared.Return(_pixels);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // A scaling kept of the pixels must not be drawn in their place once they are gone.
        _ = Interlocked.Increment(ref _version);
        EndLease();
    }

    /// <summary>Takes a lease unless the surface is disposed.</summary>
    /// <returns><see langword="true"/> when a lease was taken.</returns>
    private bool TryTakeLease() => !IsGone && TryTakeLease(ref _leases);
}
