// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text;

/// <summary>
/// Draws interface text with HyperPresentation's own fonts: each run is rasterised once into a surface of the render backend and then
/// only placed, so steady frames of text cost one placed picture per label and allocate nothing. Make one per render backend,
/// and a new one when the backend changes. Use it on the thread that draws frames.
/// </summary>
[DebuggerDisplay("FontTextPainter")]
public sealed class FontTextPainter : ITextPainter, IDisposable
{
    /// <summary>The kept runs and widths.</summary>
    private readonly TextRuns _runs;

    /// <summary>Initializes a new instance of the <see cref="FontTextPainter"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the text is drawn with.</param>
    public FontTextPainter(IRenderSurfaceFactory surfaces) => _runs = new(surfaces);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LineHeight(in TextStyle style) => TextRuns.LineHeight(style);

    /// <inheritdoc/>
    public double Measure(string text, in TextStyle style) => string.IsNullOrEmpty(text) ? 0 : _runs.Width(text, style);

    /// <inheritdoc/>
    public double Measure(string text, int length, in TextStyle style)
    {
        if (string.IsNullOrEmpty(text) || length <= 0)
        {
            return 0;
        }

        return length >= text.Length ? _runs.Width(text, style) : _runs.Measure(text.AsSpan(0, length), style);
    }

    /// <inheritdoc/>
    public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(pass);
        if (string.IsNullOrEmpty(text) || _runs.Get(text, style, argb) is not { Surface: { } surface } run)
        {
            return;
        }

        pass.DrawSurface(surface, new(Math.Round(x), Math.Round(top), run.Width, run.Height), false);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _runs.Dispose();
}
