// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Text that has been through a field's rules, held in a buffer on the stack or, for a long paste, one rented from the pool, which
/// <see cref="Dispose"/> gives back.
/// </summary>
[DebuggerDisplay("ShapedInsert: {Text.Length} characters, refused {Refusal}")]
public readonly ref struct ShapedInsert
{
    /// <summary>The characters the caller's stack buffer holds.</summary>
    private const int StackSize = 256;

    /// <summary>The pooled buffer, or <see langword="null"/> when the text is in the stack buffer.</summary>
    private readonly char[]? _rented;

    /// <summary>Initializes a new instance of the <see cref="ShapedInsert"/> struct.</summary>
    /// <param name="text">The text that is kept.</param>
    /// <param name="refusal">What the rules kept out.</param>
    /// <param name="rented">The pooled buffer the text is in, or <see langword="null"/>.</param>
    private ShapedInsert(ReadOnlySpan<char> text, TextRefusal refusal, char[]? rented)
    {
        Text = text;
        Refusal = refusal;
        _rented = rented;
    }

    /// <summary>Gets the characters the caller's stack buffer holds; longer text takes a pooled buffer.</summary>
    public static int StackLength => StackSize;

    /// <summary>Gets the text that is kept.</summary>
    public ReadOnlySpan<char> Text { get; }

    /// <summary>Gets what the rules kept out.</summary>
    public TextRefusal Refusal { get; }

    /// <summary>Puts text through the rules.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="source">The text.</param>
    /// <param name="lineBreaks">Whether line breaks pass whatever the rules say.</param>
    /// <param name="room">The most text elements the result may hold.</param>
    /// <param name="stack">A buffer on the caller's stack of <see cref="StackLength"/> characters.</param>
    /// <returns>The shaped text, to be disposed.</returns>
    public static ShapedInsert Of(TextRules rules, ReadOnlySpan<char> source, bool lineBreaks, int room, Span<char> stack)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var rented = source.Length > stack.Length ? ArrayPool<char>.Shared.Rent(source.Length) : null;
        var buffer = rented is null ? stack : rented.AsSpan();
        var written = TextInputRules.Shape(rules, source, buffer, lineBreaks, room, out var refusal);
        return new(buffer[..written], refusal, rented);
    }

    /// <summary>Gives a pooled buffer back.</summary>
    public void Dispose()
    {
        if (_rented is not null)
        {
            ArrayPool<char>.Shared.Return(_rented);
        }
    }
}
