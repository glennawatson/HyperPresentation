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

    /// <summary>Initializes a new instance of the <see cref="FontTextPainter"/> class with a set of bundled faces of its own.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the text is drawn with.</param>
    public FontTextPainter(IRenderSurfaceFactory surfaces) => _runs = new(surfaces);

    /// <summary>Initializes a new instance of the <see cref="FontTextPainter"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the text is drawn with.</param>
    /// <param name="faces">The bundled faces, which a new painter for a new backend can share so each face is read once.</param>
    public FontTextPainter(IRenderSurfaceFactory surfaces, BundledFaces faces) => _runs = new(surfaces, faces);

    /// <summary>Gets the bundled faces text is drawn with.</summary>
    public BundledFaces Faces => _runs.Faces;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LineHeight(in TextStyle style) => _runs.LineHeight(style);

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
    public double Measure(ReadOnlySpan<char> text, in TextStyle style) => text.IsEmpty ? 0 : _runs.Width(text, style);

    /// <inheritdoc/>
    public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(pass);
        if (!string.IsNullOrEmpty(text))
        {
            Place(pass, _runs.Get(text, style, argb), x, top);
        }
    }

    /// <inheritdoc/>
    public void Draw(IFramePass pass, ReadOnlySpan<char> text, double x, double top, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(pass);
        if (!text.IsEmpty)
        {
            Place(pass, _runs.Get(text, style, argb), x, top);
        }
    }

    /// <summary>
    /// Ends the frame that was just drawn and lets go of the runs no frame uses when many are kept. Call it after each presented frame,
    /// never while one is being drawn.
    /// </summary>
    /// <returns><see langword="true"/> when runs were let go.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Trim() => _runs.Trim();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _runs.Dispose();

    /// <summary>Places a run's picture, when it has one.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="run">The run.</param>
    /// <param name="x">The left edge of the run.</param>
    /// <param name="top">The top of the line.</param>
    private static void Place(IFramePass pass, TextRun run, double x, double top)
    {
        if (run.Surface is { } surface)
        {
            pass.DrawSurface(surface, new(Math.Round(x), Math.Round(top), run.Width, run.Height), false);
        }
    }
}
