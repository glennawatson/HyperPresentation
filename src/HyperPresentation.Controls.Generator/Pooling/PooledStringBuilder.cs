// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Generator.Pooling;

/// <summary>
/// Writes text into a character array rented from the shared pool, growing by renting a larger one. The generated source and
/// the C# fragments the readers write go through one, so the only string made is the finished text. Dispose it, or call
/// <see cref="ToStringAndReturn"/>, to give the array back.
/// </summary>
[DebuggerDisplay("PooledStringBuilder: {Length} characters")]
internal sealed class PooledStringBuilder : IDisposable
{
    /// <summary>The characters rented for a fragment.</summary>
    internal const int FragmentCapacity = 256;

    /// <summary>The characters rented for a whole generated file.</summary>
    internal const int SourceCapacity = 16_384;

    /// <summary>The widest invariant rendering of an <see cref="int"/>, with its sign.</summary>
    private const int MostIntegerDigits = 11;

    /// <summary>The base of the decimal rendering.</summary>
    private const int DecimalBase = 10;

    /// <summary>How many times larger each new rented array is.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The rented array, or empty once returned.</summary>
    private char[] _buffer;

    /// <summary>Initializes a new instance of the <see cref="PooledStringBuilder"/> class sized for a fragment.</summary>
    internal PooledStringBuilder()
        : this(FragmentCapacity)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PooledStringBuilder"/> class.</summary>
    /// <param name="capacity">The characters to rent up front.</param>
    internal PooledStringBuilder(int capacity) => _buffer = ArrayPool<char>.Shared.Rent(capacity);

    /// <summary>Gets the number of characters written.</summary>
    internal int Length { get; private set; }

    /// <inheritdoc/>
    public override string ToString() => Length == 0 ? string.Empty : new string(_buffer, 0, Length);

    /// <inheritdoc/>
    public void Dispose()
    {
        var buffer = _buffer;
        if (buffer.Length == 0)
        {
            return;
        }

        _buffer = [];
        Length = 0;
        ArrayPool<char>.Shared.Return(buffer);
    }

    /// <summary>Empties the builder, keeping its buffer for what is written next.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Clear() => Length = 0;

    /// <summary>Appends text.</summary>
    /// <param name="value">The text, which may be <see langword="null"/> or empty.</param>
    /// <returns>This builder.</returns>
    internal PooledStringBuilder Append(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return this;
        }

        Ensure(value!.Length);
        value.CopyTo(0, _buffer, Length, value.Length);
        Length += value.Length;
        return this;
    }

    /// <summary>Appends part of a string, without making the part a string of its own.</summary>
    /// <param name="value">The string.</param>
    /// <param name="start">Where the part starts.</param>
    /// <param name="count">The part's length.</param>
    /// <returns>This builder.</returns>
    internal PooledStringBuilder Append(string value, int start, int count)
    {
        Ensure(count);
        value.CopyTo(start, _buffer, Length, count);
        Length += count;
        return this;
    }

    /// <summary>Appends a character.</summary>
    /// <param name="value">The character.</param>
    /// <returns>This builder.</returns>
    internal PooledStringBuilder Append(char value)
    {
        Ensure(1);
        _buffer[Length] = value;
        Length++;
        return this;
    }

    /// <summary>Appends the invariant decimal rendering of a number, written straight into the array.</summary>
    /// <param name="value">The number.</param>
    /// <returns>This builder.</returns>
    internal PooledStringBuilder Append(int value)
    {
        Ensure(MostIntegerDigits);
        if (value < 0)
        {
            _buffer[Length] = '-';
            Length++;
        }

        // Counted in the negative range, so int.MinValue needs no special case.
        var remaining = value < 0 ? value : -value;
        var start = Length;
        do
        {
            _buffer[Length] = (char)('0' - (remaining % DecimalBase));
            Length++;
            remaining /= DecimalBase;
        }
        while (remaining != 0);

        Array.Reverse(_buffer, start, Length - start);
        return this;
    }

    /// <summary>Appends items with a separator between each, without joining them into a string of their own.</summary>
    /// <param name="separator">The separator.</param>
    /// <param name="items">The items.</param>
    /// <returns>This builder.</returns>
    internal PooledStringBuilder AppendJoined(string separator, string[] items)
    {
        for (var i = 0; i < items.Length; i++)
        {
            _ = (i == 0 ? this : Append(separator)).Append(items[i]);
        }

        return this;
    }

    /// <summary>Appends text followed by a line break.</summary>
    /// <param name="value">The text.</param>
    /// <returns>This builder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal PooledStringBuilder AppendLine(string? value) => Append(value).Append('\n');

    /// <summary>Appends a line break.</summary>
    /// <returns>This builder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal PooledStringBuilder AppendLine() => Append('\n');

    /// <summary>Makes the text written and gives the array back.</summary>
    /// <returns>The text.</returns>
    internal string ToStringAndReturn()
    {
        var text = ToString();
        Dispose();
        return text;
    }

    /// <summary>Makes room for more characters, renting a larger array and giving the old one back when needed.</summary>
    /// <param name="more">The characters to make room for.</param>
    private void Ensure(int more)
    {
        var needed = Length + more;
        if (needed <= _buffer.Length)
        {
            return;
        }

        var larger = ArrayPool<char>.Shared.Rent(Math.Max(needed, _buffer.Length * GrowthFactor));
        Array.Copy(_buffer, larger, Length);
        var old = _buffer;
        _buffer = larger;
        if (old.Length > 0)
        {
            ArrayPool<char>.Shared.Return(old);
        }
    }
}
