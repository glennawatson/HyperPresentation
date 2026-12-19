// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Theming;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Hosting;

/// <summary>How a window of controls opens and looks.</summary>
/// <param name="Title">The window's title.</param>
/// <param name="Width">The width it opens at, in device pixels, or 0 to let the system choose.</param>
/// <param name="Height">The height it opens at, in device pixels, or 0 to let the system choose.</param>
[DebuggerDisplay("UiWindowOptions: {Title}")]
public sealed record UiWindowOptions(string Title, int Width, int Height)
{
    /// <summary>The interface text size in points when none is asked for.</summary>
    private const double DefaultTextPoints = 10;

    /// <summary>Gets the colours; the calm light scheme unless asked.</summary>
    public ControlPalette Palette { get; init; } = SoftPalettes.Light;

    /// <summary>Gets the themes a layout's <c>theme</c> picks from; the built-in ones unless the app changes them.</summary>
    public ThemeSet Themes
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    } = ThemeSet.BuiltIn;

    /// <summary>Gets the interface text size in points, which sizes every control with it.</summary>
    public double TextPoints { get; init; } = DefaultTextPoints;

    /// <summary>Gets how much room controls have; compact unless asked, as desktop tools are.</summary>
    public ControlDensity Density { get; init; }

    /// <summary>Gets a value indicating whether moving pictures hold still; on by default, as motion distracts many readers.</summary>
    public bool ReduceMotion { get; init; } = true;

    /// <summary>Gets the appearance of scroll bars, preserved across scale and backend changes.</summary>
    public Painting.ScrollBarStyle ScrollBars { get; init; }

    /// <summary>Gets how long the pointer rests on a control before its tool tip shows, in milliseconds.</summary>
    public int ToolTipDelay { get; init; } = 700;

    /// <summary>
    /// Gets what the system gives video and sound players, such as hardware video decoders and sound output; <see langword="null"/>
    /// for the managed decoders of HyperCodecs and no sound. The app launchers fill this in for the platform.
    /// </summary>
    public IMediaPlatform? Media { get; init; }

    /// <summary>
    /// Gets the table of keys the window follows, or <see langword="null"/> to give the window its own table with the controls' usual keys.
    /// Give every window the same registry so a change of keys reaches them all.
    /// </summary>
    public KeyBindingRegistry? KeyBindings { get; init; }

    /// <summary>Gets the logger the window and its controls report failures to; nothing is written unless the app gives one.</summary>
    public ILogger Logger { get; init; } = NullLogger.Instance;
}
