// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The bytes of a stream read into a pooled array, returned to the pool when this is disposed.</summary>
/// <remarks>Internal: a pooled buffer wrapper, and exposing it would fix how the file loaders rent memory.</remarks>
internal sealed class PooledBytes : IDisposable
{
    /// <summary>The first size asked of the pool.</summary>
    private const int FirstSize = 4096;

    /// <summary>How many times larger each new array is than the one before.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The pooled array.</summary>
    private byte[]? _array;

    /// <summary>Initializes a new instance of the <see cref="PooledBytes"/> class.</summary>
    /// <param name="array">The pooled array.</param>
    /// <param name="length">The bytes in it.</param>
    private PooledBytes(byte[] array, int length)
    {
        _array = array;
        Length = length;
    }

    /// <summary>Gets the number of bytes.</summary>
    internal int Length { get; }

    /// <summary>Gets the bytes.</summary>
    internal ReadOnlySpan<byte> Span => _array.AsSpan(0, Length);

    /// <summary>Returns the array to the pool.</summary>
    public void Dispose()
    {
        if (_array is not { } array)
        {
            return;
        }

        _array = null;
        ArrayPool<byte>.Shared.Return(array);
    }

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="limit">The most bytes to read.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="InvalidDataException">The stream holds more than the limit.</exception>
    internal static async ValueTask<PooledBytes> ReadAsync(Stream stream, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var array = ArrayPool<byte>.Shared.Rent(FirstSize);
        var length = 0;
        try
        {
            while (true)
            {
                var read = await stream.ReadAsync(array.AsMemory(length), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return new(array, length);
                }

                length += read;
                if (length > limit)
                {
                    throw new InvalidDataException($"The key binding file is larger than {limit} bytes.");
                }

                if (length == array.Length)
                {
                    array = Grow(array, length);
                }
            }
        }
        catch
        {
            ArrayPool<byte>.Shared.Return(array);
            throw;
        }
    }

    /// <summary>Swaps an array for one twice as large that holds the same bytes.</summary>
    /// <param name="array">The array.</param>
    /// <param name="length">The bytes in it.</param>
    /// <returns>The larger array.</returns>
    private static byte[] Grow(byte[] array, int length)
    {
        var larger = ArrayPool<byte>.Shared.Rent(array.Length * GrowthFactor);
        array.AsSpan(0, length).CopyTo(larger);
        ArrayPool<byte>.Shared.Return(array);
        return larger;
    }
}
