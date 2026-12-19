// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The themes of an app: the built-in ones with the app's changes to each. An <c>app.ui.json</c> writes one from its <c>themes</c>, and
/// code makes one with <see cref="With"/>. A window looks its palette up here each time its theme changes.
/// </summary>
[DebuggerDisplay("ThemeSet: {_changes.Count} changed themes")]
public sealed class ThemeSet
{
    /// <summary>The app's changes by theme.</summary>
    private readonly Dictionary<ThemeKind, ThemeColors> _changes;

    /// <summary>Initializes a new instance of the <see cref="ThemeSet"/> class.</summary>
    /// <param name="changes">The app's changes by theme.</param>
    private ThemeSet(Dictionary<ThemeKind, ThemeColors> changes) => _changes = changes;

    /// <summary>Gets the built-in themes with nothing changed.</summary>
    public static ThemeSet BuiltIn { get; } = new([]);

    /// <summary>Makes a set with the changes of one more theme.</summary>
    /// <param name="kind">The theme. The changes of <see cref="ThemeKind.System"/> are those of light or dark, whichever the desktop is.</param>
    /// <param name="colors">The app's changes.</param>
    /// <returns>The set; this one is left as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="colors"/> is <see langword="null"/>.</exception>
    public ThemeSet With(ThemeKind kind, ThemeColors colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        return new(new(_changes) { [kind] = colors });
    }

    /// <summary>Gets the palette of a theme with the app's changes.</summary>
    /// <param name="kind">The theme.</param>
    /// <returns>The palette.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ControlPalette For(ThemeKind kind) => Adapt(kind, Themes.For(kind));

    /// <summary>
    /// Adds the app's changes to a palette. A palette read from the desktop keeps its colours and takes only the tones and styles, because
    /// the person chose those colours.
    /// </summary>
    /// <param name="kind">The theme the palette is of.</param>
    /// <param name="palette">The palette.</param>
    /// <returns>The palette with the changes.</returns>
    public ControlPalette Adapt(ThemeKind kind, ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        if (kind != ThemeKind.System)
        {
            return _changes.TryGetValue(kind, out var own) ? own.ApplyTo(palette) : palette;
        }

        var shown = palette.IsDark ? ThemeKind.Dark : ThemeKind.Light;
        return _changes.TryGetValue(shown, out var like) ? like.AddTo(palette) : palette;
    }
}
