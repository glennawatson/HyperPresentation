// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Blocks;

/// <summary>
/// Where each block of a list stands from the top: the height of every block that has been set, an estimate for the rest from the
/// average of those, and the lines of the blocks in hand.
/// </summary>
[DebuggerDisplay("BlockFlow: {_heights.Length} blocks, {_measured} measured")]
public sealed class BlockFlow
{
    /// <summary>The lines of text a block is taken to have before any block has been measured.</summary>
    private const int GuessedLines = 3;

    /// <summary>How far apart two heights can be and still count as the same.</summary>
    private const double Tolerance = 0.5;

    /// <summary>The height of each block, or NaN until it is measured.</summary>
    private double[] _heights = [];

    /// <summary>The distance from the top to each block, and past the last block to the end; one more than there are blocks.</summary>
    private double[] _tops = [0];

    /// <summary>The lines of each block in hand, or <see langword="null"/>.</summary>
    private WrappedText?[] _lines = [];

    /// <summary>The number of blocks measured.</summary>
    private int _measured;

    /// <summary>The heights of the blocks measured added up.</summary>
    private double _measuredHeight;

    /// <summary>The height taken for a block that has not been measured.</summary>
    private double _estimate;

    /// <summary>Whether a measure has changed since the tops were last worked out.</summary>
    private bool _dirty = true;

    /// <summary>Gets the number of blocks.</summary>
    public int Count => _heights.Length;

    /// <summary>Gets the height of all the blocks, estimated for those not measured.</summary>
    public double Total => _tops[^1];

    /// <summary>Starts again for a number of blocks, none measured.</summary>
    /// <param name="count">The number of blocks.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count is below 0, or too large for the array of block tops, which holds one more than the count.</exception>
    public void Reset([Range(0, int.MaxValue)] int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(count, Array.MaxLength);
        _heights = new double[count];
        _lines = new WrappedText?[count];
        _tops = new double[count + 1];
        Forget();
    }

    /// <summary>
    /// Takes a new number of blocks. Blocks before the first changed one keep what was measured, and so do those whose lines are
    /// in hand, until their new text arrives; the rest are estimated again.
    /// </summary>
    /// <param name="count">The number of blocks.</param>
    /// <param name="first">The first block that may differ.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count or the first block is below 0, or the count is too large for the array of block tops.</exception>
    public void Resize([Range(0, int.MaxValue)] int count, [Range(0, int.MaxValue)] int first)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(count, Array.MaxLength);
        ArgumentOutOfRangeException.ThrowIfNegative(first);
        var before = _heights.Length;
        Array.Resize(ref _heights, count);
        Array.Resize(ref _lines, count);
        Array.Resize(ref _tops, count + 1);
        if (count > before)
        {
            Array.Fill(_heights, double.NaN, before, count - before);
        }

        _measured = 0;
        _measuredHeight = 0;
        for (var i = 0; i < count; i++)
        {
            if (i >= first && _lines[i] is null)
            {
                _heights[i] = double.NaN;
            }

            if (double.IsNaN(_heights[i]))
            {
                continue;
            }

            _measured++;
            _measuredHeight += _heights[i];
        }

        _dirty = true;
    }

    /// <summary>Forgets every measure and every line, as a change of width or type does.</summary>
    public void Forget()
    {
        Array.Fill(_heights, double.NaN);
        Array.Clear(_lines);
        _measured = 0;
        _measuredHeight = 0;
        _dirty = true;
    }

    /// <summary>Sets a block's lines and height for a width.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="width">The width a line may take.</param>
    /// <param name="index">The block's number.</param>
    /// <param name="block">The block.</param>
    /// <exception cref="ArgumentOutOfRangeException">The block's number is not one of the blocks.</exception>
    public void Measure(ControlLook look, in TextTypography typography, double width, [Range(0, int.MaxValue)] int index, TextBlock block)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(block);
        ThrowIfNotBlock(index);
        var style = BlockTypesetter.StyleOf(look, typography, block.HeadingLevel);
        var wrapped = BlockTypesetter.Wrap(look, block.Text, style, width);
        var height = (wrapped.Lines.Length * BlockTypesetter.LineStep(look, typography, style)) + BlockTypesetter.ParagraphGap(look, typography, style);
        if (!double.IsNaN(_heights[index]))
        {
            _measured--;
            _measuredHeight -= _heights[index];
        }

        _heights[index] = height;
        _lines[index] = wrapped;
        _measured++;
        _measuredHeight += height;
        _dirty = true;
    }

    /// <summary>Lets go of a block's lines, keeping its height.</summary>
    /// <param name="index">The block's number.</param>
    /// <exception cref="ArgumentOutOfRangeException">The block's number is not one of the blocks.</exception>
    public void Drop([Range(0, int.MaxValue)] int index)
    {
        ThrowIfNotBlock(index);
        _lines[index] = null;
    }

    /// <summary>Gets a block's lines.</summary>
    /// <param name="index">The block's number.</param>
    /// <returns>The lines, or <see langword="null"/> when the block is not in hand.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The block's number is not one of the blocks.</exception>
    public WrappedText? LinesOf([Range(0, int.MaxValue)] int index)
    {
        ThrowIfNotBlock(index);
        return _lines[index];
    }

    /// <summary>Works out where every block stands, from the heights set and an estimate for the rest.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <returns><see langword="true"/> when the total height changed.</returns>
    public bool Rebuild(ControlLook look, in TextTypography typography)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (!_dirty)
        {
            return false;
        }

        _dirty = false;
        var before = Total;
        var body = BlockTypesetter.StyleOf(look, typography, 0);
        _estimate = _measured > 0
            ? _measuredHeight / _measured
            : (BlockTypesetter.LineStep(look, typography, body) * GuessedLines) + BlockTypesetter.ParagraphGap(look, typography, body);
        var at = 0.0;
        for (var i = 0; i < _heights.Length; i++)
        {
            _tops[i] = at;
            at += double.IsNaN(_heights[i]) ? _estimate : _heights[i];
        }

        _tops[^1] = at;
        return Math.Abs(at - before) > Tolerance;
    }

    /// <summary>Gets the distance from the top to a block; past the last block, the end.</summary>
    /// <param name="index">The block's number.</param>
    /// <returns>The distance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double TopOf(int index) => _tops[Math.Clamp(index, 0, _heights.Length)];

    /// <summary>Gets the height of a block, estimated while it is not measured.</summary>
    /// <param name="index">The block's number.</param>
    /// <returns>The height.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The block's number is not one of the blocks.</exception>
    public double HeightOf([Range(0, int.MaxValue)] int index)
    {
        ThrowIfNotBlock(index);
        return _tops[index + 1] - _tops[index];
    }

    /// <summary>Finds the block that holds a distance from the top.</summary>
    /// <param name="y">The distance.</param>
    /// <returns>The block's number, the first for a negative distance and the last past the end; -1 when there are no blocks.</returns>
    public int IndexAt(double y)
    {
        if (_heights.Length == 0)
        {
            return -1;
        }

        var low = 0;
        var high = _heights.Length - 1;
        while (low < high)
        {
            var middle = low + ((high - low + 1) / Divisors.Half);
            if (_tops[middle] <= y)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    /// <summary>Refuses a number that is not one of the blocks.</summary>
    /// <param name="index">The block's number.</param>
    private void ThrowIfNotBlock(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _heights.Length);
    }
}
