// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Text;

/// <summary>Compares the keys of kept runs and widths by their text, style and colour, and finds one from text that is still in a buffer.</summary>
[DebuggerDisplay("TextKeyComparer")]
public sealed class TextKeyComparer :
    IEqualityComparer,
    IEqualityComparer<TextRunKey>,
    IEqualityComparer<TextWidthKey>,
    IAlternateEqualityComparer<TextRunSpanKey, TextRunKey>,
    IAlternateEqualityComparer<TextWidthSpanKey, TextWidthKey>
{
    /// <summary>Gets the one comparer, which holds no state.</summary>
    public static TextKeyComparer Instance { get; } = new();

    /// <inheritdoc/>
    public bool Equals(TextRunKey x, TextRunKey y) => x.Color == y.Color && x.Style == y.Style && string.Equals(x.Text, y.Text, StringComparison.Ordinal);

    /// <inheritdoc/>
    public bool Equals(TextWidthKey x, TextWidthKey y) => x.Style == y.Style && string.Equals(x.Text, y.Text, StringComparison.Ordinal);

    /// <inheritdoc/>
    public bool Equals(TextRunSpanKey alternate, TextRunKey other) =>
        alternate.Color == other.Color && alternate.Style == other.Style && alternate.Text.SequenceEqual(other.Text);

    /// <inheritdoc/>
    public bool Equals(TextWidthSpanKey alternate, TextWidthKey other) => alternate.Style == other.Style && alternate.Text.SequenceEqual(other.Text);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(TextRunKey obj) => HashCode.Combine(string.GetHashCode(obj.Text.AsSpan()), obj.Style, obj.Color);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(TextWidthKey obj) => HashCode.Combine(string.GetHashCode(obj.Text.AsSpan()), obj.Style);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(TextRunSpanKey alternate) => HashCode.Combine(string.GetHashCode(alternate.Text), alternate.Style, alternate.Color);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(TextWidthSpanKey alternate) => HashCode.Combine(string.GetHashCode(alternate.Text), alternate.Style);

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">Thrown when the two objects are not keys of the same kind.</exception>
    bool IEqualityComparer.Equals(object? x, object? y)
    {
        if (x is null && y is null)
        {
            return true;
        }

        if (x is TextRunKey run && y is TextRunKey otherRun)
        {
            return Equals(run, otherRun);
        }

        if (x is TextWidthKey width && y is TextWidthKey otherWidth)
        {
            return Equals(width, otherWidth);
        }

        throw new ArgumentException("The objects are not keys of the same kind.", nameof(y));
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="obj"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="obj"/> is not a run key or a width key.</exception>
    int IEqualityComparer.GetHashCode(object obj) => obj switch
    {
        null => throw new ArgumentNullException(nameof(obj)),
        TextRunKey run => GetHashCode(run),
        TextWidthKey width => GetHashCode(width),
        _ => throw new ArgumentException("The object is not a run key or a width key.", nameof(obj)),
    };

    /// <inheritdoc/>
    TextRunKey IAlternateEqualityComparer<TextRunSpanKey, TextRunKey>.Create(TextRunSpanKey alternate) => new(alternate.Text.ToString(), alternate.Style, alternate.Color);

    /// <inheritdoc/>
    TextWidthKey IAlternateEqualityComparer<TextWidthSpanKey, TextWidthKey>.Create(TextWidthSpanKey alternate) => new(alternate.Text.ToString(), alternate.Style);
}
