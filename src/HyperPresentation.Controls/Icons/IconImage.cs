// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// One baked icon an end point has loaded: what the build wrote, checked against the one format the end point reads. It holds only its
/// table of sizes; the rows of a size are read from the baked bytes when a surface of that size is made, and nothing here converts a
/// picture. Two icons with the same <see cref="Id"/> hold the same pixels.
/// </summary>
[DebuggerDisplay("IconImage: {Name} {Levels.Length} sizes")]
public sealed class IconImage : IEquatable<IconImage>
{
    /// <summary>The table of sizes, smallest first.</summary>
    private readonly BakedLevel[] _levels;

    /// <summary>Gives the baked bytes.</summary>
    private readonly BakedSource _source;

    /// <summary>Which icon of the source this is.</summary>
    private readonly int _index;

    /// <summary>The length the baked bytes had when they were checked.</summary>
    private readonly int _length;

    /// <summary>Initializes a new instance of the <see cref="IconImage"/> class.</summary>
    /// <param name="name">The name.</param>
    /// <param name="header">What the baked bytes say.</param>
    /// <param name="levels">The table of sizes.</param>
    /// <param name="source">Gives the baked bytes.</param>
    /// <param name="index">Which icon of the source this is.</param>
    /// <param name="tone">The name of the icon's colour in the theme, or empty for none.</param>
    private IconImage(string name, in BakedHeader header, BakedLevel[] levels, BakedSource source, int index, string tone)
    {
        Name = name;
        Tone = tone;
        Id = header.Id;
        IsMask = header.IsMask;
        Target = header.Target;
        _length = header.Length;
        _levels = levels;
        _source = source;
        _index = index;
    }

    /// <summary>Gets the name the layouts show the icon by.</summary>
    public string Name { get; }

    /// <summary>Gets the name of the colour the icon asks the theme for, or empty for the control's text colour.</summary>
    public string Tone { get; }

    /// <summary>Gets the identity of the icon's pixels.</summary>
    public long Id { get; }

    /// <summary>Gets a value indicating whether the icon is a mask drawn in the control's colour, which follows the theme; otherwise it is drawn as it is.</summary>
    public bool IsMask { get; }

    /// <summary>Gets the end point the icon is baked for.</summary>
    public BakeTarget Target { get; }

    /// <summary>Gets the baked sizes, smallest first.</summary>
    public ReadOnlySpan<BakedLevel> Levels => _levels;

    /// <summary>Gets the bytes the icon holds while loaded: its table of sizes, as the baked rows stay where the build put them.</summary>
    public long HeldBytes => BakedLayout.HeaderBytes + ((long)_levels.Length * BakedLayout.LevelBytes);

    /// <summary>Checks baked bytes and makes the icon of them.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="target">The end point that is loading it, whose format the bytes must be in.</param>
    /// <param name="source">Gives the baked bytes.</param>
    /// <param name="index">Which icon of the source.</param>
    /// <returns>The icon.</returns>
    /// <exception cref="InvalidDataException">The bytes are not exactly what the end point's loader accepts.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IconImage Open([StringLength(int.MaxValue, MinimumLength = 1)] string name, BakeTarget target, BakedSource source, int index) =>
        Open(name, target, source, index, string.Empty);

    /// <summary>Checks baked bytes and makes the icon of them, with the name of its colour in the theme.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="target">The end point that is loading it, whose format the bytes must be in.</param>
    /// <param name="source">Gives the baked bytes.</param>
    /// <param name="index">Which icon of the source.</param>
    /// <param name="tone">The name of the icon's colour in the theme, or empty for none.</param>
    /// <returns>The icon.</returns>
    /// <exception cref="InvalidDataException">The bytes are not exactly what the end point's loader accepts.</exception>
    public static IconImage Open([StringLength(int.MaxValue, MinimumLength = 1)] string name, BakeTarget target, BakedSource source, int index, string tone)
    {
        ArgumentNullException.ThrowIfNull(tone);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(source);
        var baked = source(index);
        if (BakedLayout.Check(baked, target, out var header) is { } fault)
        {
            throw new InvalidDataException($"The icon \"{name}\" cannot be loaded: {fault}.");
        }

        var levels = new BakedLevel[header.LevelCount];
        for (var i = 0; i < levels.Length; i++)
        {
            levels[i] = BakedLayout.ReadLevel(baked, i);
        }

        return new(name, in header, levels, source, index, tone);
    }

    /// <summary>Gets the colour a surface of the icon is made for, so surfaces that look the same are shared.</summary>
    /// <param name="argb">The control's text colour.</param>
    /// <returns>The colour for a mask, or 0 for a picture, which looks the same in every colour.</returns>
    public uint ColorFor(uint argb) => IsMask ? argb : 0;

    /// <summary>Finds the baked size to draw at a side: the smallest that is at least as big, or the biggest when none is.</summary>
    /// <param name="side">The side the icon is drawn at in device pixels.</param>
    /// <returns>The size.</returns>
    public BakedLevel LevelFor(int side)
    {
        foreach (var level in _levels)
        {
            if (level.Size >= side)
            {
                return level;
            }
        }

        return _levels[^1];
    }

    /// <summary>Writes a baked size into a surface's pixels, a mask in a colour or a picture as it is.</summary>
    /// <param name="target">The surface's pixels, as big as the size.</param>
    /// <param name="size">The baked size to write.</param>
    /// <param name="argb">The colour as given by <see cref="ColorFor"/>.</param>
    /// <returns><see langword="true"/> when the icon has the size and it was written.</returns>
    public bool Write(RenderTarget target, int size, uint argb)
    {
        var baked = _source(_index);
        if (baked.Length != _length)
        {
            return false;
        }

        if (target.Width != size || target.Height != size)
        {
            return false;
        }

        foreach (var level in _levels)
        {
            if (level.Size != size)
            {
                continue;
            }

            WriteRows(baked, level, target, argb);
            return true;
        }

        return false;
    }

    /// <inheritdoc/>
    public bool Equals(IconImage? other) => other is not null && other.Id == Id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is IconImage other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Id.GetHashCode();

    /// <summary>Copies the rows of a size into a surface, taking out the padding the end point's alignment put at their ends.</summary>
    /// <param name="baked">The baked bytes.</param>
    /// <param name="level">The size.</param>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="argb">The colour of a mask.</param>
    private void WriteRows(ReadOnlySpan<byte> baked, in BakedLevel level, RenderTarget target, uint argb)
    {
        var pixelBytes = BakedLayout.PixelBytes(IsMask);
        for (var y = 0; y < level.Size; y++)
        {
            var row = baked.Slice(level.Offset + (y * level.RowBytes), level.Size * pixelBytes);
            var into = target.Pixels.Slice(y * target.Stride, level.Size * sizeof(uint));
            if (IsMask)
            {
                IconRaster.TintRow(row, into, argb);
            }
            else
            {
                row.CopyTo(into);
            }
        }
    }
}
