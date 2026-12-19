// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A source whose sheets are each one plain colour of their own, so a pixel tells which sheet it is from.</summary>
/// <param name="sizes">The sheets' sizes.</param>
internal sealed class TintedSource(params SheetSize[] sizes) : ISheetSource
{
    /// <summary>The colour of the first sheet, as 0xAARRGGBB.</summary>
    private const uint FirstInk = 0xFF204060;

    /// <summary>What each next sheet's colour adds.</summary>
    private const uint InkStep = 0x00300810;

    /// <summary>The sources made, so each has its own id.</summary>
    private static int _made;

    /// <inheritdoc/>
    public int Id { get; } = Interlocked.Increment(ref _made) << 16;

    /// <inheritdoc/>
    public int SheetCount => sizes.Length;

    /// <inheritdoc/>
    public bool IsDisposed => false;

    /// <inheritdoc/>
    public SheetSize SizeOf(int sheet) => sizes[sheet];

    /// <inheritdoc/>
    public bool Render(in SheetRender render, RenderTarget target)
    {
        for (var row = 0; row < target.Height; row++)
        {
            MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(row * target.Stride, target.Width * sizeof(uint))).Fill(InkOf(render.Sheet));
        }

        return true;
    }

    /// <summary>Gets a sheet's colour.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The colour.</returns>
    internal static uint InkOf(int sheet) => FirstInk + (InkStep * (uint)sheet);
}
