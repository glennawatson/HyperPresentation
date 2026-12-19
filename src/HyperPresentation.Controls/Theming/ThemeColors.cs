// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// What an app changes about a built-in theme: the accent, the colours of surfaces, the tones of icons and the named styles. Anything left
/// out keeps the theme's own value, so an app states only what makes it different.
/// </summary>
[DebuggerDisplay("ThemeColors: accent {Accent}, {Styles.Count} styles")]
public sealed record ThemeColors
{
    /// <summary>Gets the accent as 0xAARRGGBB, or <see langword="null"/> for the theme's.</summary>
    public uint? Accent { get; init; }

    /// <summary>Gets the colours of window backgrounds and labels.</summary>
    public SurfaceColors Window { get; init; }

    /// <summary>Gets the colours of buttons and combo boxes.</summary>
    public SurfaceColors Button { get; init; }

    /// <summary>Gets the colours of text fields, lists and other views.</summary>
    public SurfaceColors View { get; init; }

    /// <summary>Gets the colours of menu bars, tool bars, status bars and tab strips.</summary>
    public SurfaceColors Header { get; init; }

    /// <summary>Gets the colours of chosen items.</summary>
    public SurfaceColors Selection { get; init; }

    /// <summary>Gets the colours of tool tips.</summary>
    public SurfaceColors Tooltip { get; init; }

    /// <summary>Gets the colours of icons by tone.</summary>
    public IconTones Tones { get; init; } = IconTones.None;

    /// <summary>Gets the styles elements name.</summary>
    public ControlStyles Styles { get; init; } = ControlStyles.None;

    /// <summary>Makes a palette with these changes.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <returns>The palette.</returns>
    public ControlPalette ApplyTo(ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var accented = Accent is { } accent ? ControlStyle.WithAccent(palette, accent) : palette;
        return AddTo(accented with
        {
            Window = Window.ApplyTo(accented.Window),
            Button = Button.ApplyTo(accented.Button),
            View = View.ApplyTo(accented.View),
            Header = Header.ApplyTo(accented.Header),
            Selection = Selection.ApplyTo(accented.Selection),
            Tooltip = Tooltip.ApplyTo(accented.Tooltip),
        });
    }

    /// <summary>Adds only the tones and styles to a palette, whose own colours the person chose for their desktop.</summary>
    /// <param name="palette">The palette that keeps its colours.</param>
    /// <returns>The palette with the tones and styles.</returns>
    public ControlPalette AddTo(ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette with { Tones = Tones, Styles = Styles };
    }
}
