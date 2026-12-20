// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.CodeGeneration;

/// <summary>
/// Writes generated C#, keeping track of the indentation so that what writes a line never spells it out. A line is indented when its
/// first character is written, a blank line has no trailing spaces, and every line ends with <c>\n</c>. Code says what it writes, a line
/// or a block, so a piece lands at the right depth wherever it is written. Dispose it to give its buffer back.
/// </summary>
/// <remarks>It follows the writer of ReactiveUI.Binding.SourceGenerators; the C# constructs are in <see cref="SourceWriterExtensions"/>.</remarks>
[DebuggerDisplay("SourceWriter: {Length} characters at level {Level}")]
internal sealed class SourceWriter : IDisposable
{
    /// <summary>The spaces one level adds.</summary>
    internal const int IndentWidth = 4;

    /// <summary>The text.</summary>
    private readonly PooledStringBuilder _text;

    /// <summary>The length of the text as the current line began, which it still is while nothing is on the line.</summary>
    private int _lineStart;

    /// <summary>Initializes a new instance of the <see cref="SourceWriter"/> class sized for a whole file.</summary>
    internal SourceWriter()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SourceWriter"/> class for a piece of a file.</summary>
    /// <param name="level">The level it starts at, which is that of the place the piece goes.</param>
    internal SourceWriter(int level)
    {
        _text = new(PooledStringBuilder.SourceCapacity);
        Level = level;
    }

    /// <summary>Gets how many levels deep the next line is.</summary>
    internal int Level { get; private set; }

    /// <summary>Gets the number of characters written.</summary>
    internal int Length => _text.Length;

    /// <inheritdoc/>
    public override string ToString() => _text.ToString();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _text.Dispose();

    /// <summary>Goes one level deeper.</summary>
    /// <returns>The writer.</returns>
    internal SourceWriter Indent()
    {
        Level++;
        return this;
    }

    /// <summary>Goes one level back.</summary>
    /// <returns>The writer.</returns>
    /// <exception cref="InvalidOperationException">The writer is at the outermost level.</exception>
    internal SourceWriter Outdent()
    {
        if (Level == 0)
        {
            throw new InvalidOperationException("The writer is already at the outermost level.");
        }

        Level--;
        return this;
    }

    /// <summary>Writes text, indented when it starts a line.</summary>
    /// <param name="text">The text, with no line break in it.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Append(string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            StartLine();
            _ = _text.Append(text);
        }

        return this;
    }

    /// <summary>Writes part of a text, indented when it starts a line.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the part starts.</param>
    /// <param name="count">How long it is.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Append(string text, int start, int count)
    {
        if (count > 0)
        {
            StartLine();
            _ = _text.Append(text, start, count);
        }

        return this;
    }

    /// <summary>Writes a character, indented when it starts a line.</summary>
    /// <param name="value">The character, which is no line break.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Append(char value)
    {
        StartLine();
        _ = _text.Append(value);
        return this;
    }

    /// <summary>Writes a whole number, indented when it starts a line.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Append(int value)
    {
        StartLine();
        _ = _text.Append(value);
        return this;
    }

    /// <summary>Writes items with a separator between them.</summary>
    /// <param name="separator">The separator.</param>
    /// <param name="items">The items.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter AppendJoined(string separator, string[] items)
    {
        if (items.Length > 0)
        {
            StartLine();
            _ = _text.AppendJoined(separator, items);
        }

        return this;
    }

    /// <summary>Ends the line; at the start of one, leaves it blank.</summary>
    /// <returns>The writer.</returns>
    internal SourceWriter EndLine()
    {
        _ = _text.AppendLine();
        _lineStart = _text.Length;
        return this;
    }

    /// <summary>Writes a blank line.</summary>
    /// <returns>The writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter BlankLine() => EndLine();

    /// <summary>Writes text and ends the line.</summary>
    /// <param name="text">The text, with no line break in it.</param>
    /// <returns>The writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter Line(string? text) => Append(text).EndLine();

    /// <summary>Writes several lines, each at the writer's level plus the indentation it has itself, as a raw string literal gives them.</summary>
    /// <param name="block">The lines; the last needs no line break.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Lines(string block)
    {
        var start = 0;
        while (start < block.Length)
        {
            var end = block.IndexOf('\n', start);
            var next = end < 0 ? block.Length : end + 1;
            _ = Append(block, start, (end < 0 ? block.Length : end) - start).EndLine();
            start = next;
        }

        return this;
    }

    /// <summary>Writes what another writer has written at this writer's level, ending the line.</summary>
    /// <param name="piece">The other writer, which started at this level.</param>
    /// <returns>The writer.</returns>
    internal SourceWriter Written(SourceWriter piece)
    {
        _ = _text.Append(piece.ToString());
        _lineStart = _text.Length;
        return this;
    }

    /// <summary>Opens a block on a line of its own.</summary>
    /// <returns>The writer, inside the block.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter OpenBlock() => Line("{").Indent();

    /// <summary>Closes a block on a line of its own.</summary>
    /// <returns>The writer, after the block.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter CloseBlock() => Outdent().Line("}");

    /// <summary>Closes a block and writes what follows it on the same line.</summary>
    /// <param name="trailer">What follows, such as <c>);</c>.</param>
    /// <returns>The writer, after the block.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter CloseBlock(string trailer) => Outdent().Append('}').Line(trailer);

    /// <summary>Writes the indentation when nothing is on the line yet.</summary>
    private void StartLine()
    {
        if (_text.Length != _lineStart)
        {
            return;
        }

        for (var i = 0; i < Level; i++)
        {
            _ = _text.Append("    ");
        }
    }
}
