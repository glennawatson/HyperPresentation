// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Painting;

/// <summary>What controls are drawn with: the colours, the sizes, the cached shapes of the frame's backend, and the app's text.</summary>
/// <param name="Palette">The colours.</param>
/// <param name="Metrics">The sizes.</param>
/// <param name="Shapes">The cached shapes of the backend the frame is drawn by.</param>
/// <param name="Text">Measures and draws text.</param>
[DebuggerDisplay("ControlLook: {Palette.Name}, text {Metrics.TextSize} px")]
public sealed record ControlLook(ControlPalette Palette, ControlMetrics Metrics, ShapeCache Shapes, ITextPainter Text)
{
    /// <summary>Gets a value indicating whether moving pictures hold still, such as a busy indicator, for those who find motion distracting.</summary>
    public bool ReduceMotion { get; init; }

    /// <summary>Gets the shared appearance of scroll bars, including contrast overrides.</summary>
    public ScrollBarStyle ScrollBars { get; init; }

    /// <summary>Gets the icons of the screens that are open in the window, or <see langword="null"/> for a window that has none.</summary>
    public IconSet? Icons { get; init; }

    /// <summary>Gets the style of regular interface text.</summary>
    public TextStyle Body => new(Metrics.TextSize, TextWeight.Normal);

    /// <summary>Gets the style of strong interface text.</summary>
    public TextStyle Strong => new(Metrics.TextSize, TextWeight.Strong);
}
