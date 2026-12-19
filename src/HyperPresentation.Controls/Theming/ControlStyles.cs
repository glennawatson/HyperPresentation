// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The styles a theme has by name. An element names one with its <c>style</c>, and it and everything in it is drawn with that style.
/// HyperPresentation gives the names no meaning and has none of its own. An element whose style the theme does not have is drawn as the
/// theme draws it.
/// </summary>
[DebuggerDisplay("ControlStyles: {_styles.Count} styles")]
public sealed class ControlStyles
{
    /// <summary>The styles by name.</summary>
    private readonly Dictionary<string, ControlStyle> _styles;

    /// <summary>Initializes a new instance of the <see cref="ControlStyles"/> class.</summary>
    /// <param name="styles">The styles by name.</param>
    private ControlStyles(Dictionary<string, ControlStyle> styles) => _styles = styles;

    /// <summary>Gets the styles of a theme that has none.</summary>
    public static ControlStyles None { get; } = new([with(StringComparer.OrdinalIgnoreCase)]);

    /// <summary>Gets the number of styles.</summary>
    public int Count => _styles.Count;

    /// <summary>Makes the styles of a theme.</summary>
    /// <param name="styles">The styles by name; the names are not case sensitive.</param>
    /// <returns>The styles, which do not change when <paramref name="styles"/> does.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="styles"/> is <see langword="null"/>.</exception>
    public static ControlStyles Of(IEnumerable<KeyValuePair<string, ControlStyle>> styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        Dictionary<string, ControlStyle> copy = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (name, style) in styles)
        {
            copy[name] = style;
        }

        return new(copy);
    }

    /// <summary>Finds a style.</summary>
    /// <param name="name">The style's name.</param>
    /// <returns>The style, or <see langword="null"/> when the theme has none of the name.</returns>
    public ControlStyle? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _styles.GetValueOrDefault(name);
    }
}
