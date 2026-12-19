// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The colours an app gives to icons by name. A layout can give an icon a <c>tone</c>, which is only a name the app chooses; where the
/// theme has a colour for that name, a mask icon is drawn in it instead of the control's text colour. HyperPresentation gives the names
/// no meaning and has none of its own, so what a tone stands for is the app's concern. A disabled control, and an icon whose tone the
/// theme has no colour for, keep the text colour.
/// </summary>
[DebuggerDisplay("IconTones: {_colors.Count} tones")]
public sealed class IconTones
{
    /// <summary>The colours by tone name, as 0xAARRGGBB.</summary>
    private readonly Dictionary<string, uint> _colors;

    /// <summary>Initializes a new instance of the <see cref="IconTones"/> class.</summary>
    /// <param name="colors">The colours by tone name.</param>
    private IconTones(Dictionary<string, uint> colors) => _colors = colors;

    /// <summary>Gets the tones of a theme that gives icons no colours of their own.</summary>
    public static IconTones None { get; } = new([with(StringComparer.OrdinalIgnoreCase)]);

    /// <summary>Gets the number of tones that have a colour.</summary>
    public int Count => _colors.Count;

    /// <summary>Makes the tones of a theme.</summary>
    /// <param name="colors">The colours by tone name, as 0xAARRGGBB; the names are not case sensitive.</param>
    /// <returns>The tones, which do not change when <paramref name="colors"/> does.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="colors"/> is <see langword="null"/>.</exception>
    public static IconTones Of(IEnumerable<KeyValuePair<string, uint>> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        Dictionary<string, uint> copy = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (name, argb) in colors)
        {
            copy[name] = argb;
        }

        return new(copy);
    }

    /// <summary>Finds the colour of a tone.</summary>
    /// <param name="tone">The tone's name.</param>
    /// <param name="argb">Receives the colour.</param>
    /// <returns><see langword="true"/> when the theme has a colour for the tone.</returns>
    public bool TryFind(string tone, out uint argb)
    {
        ArgumentNullException.ThrowIfNull(tone);
        return _colors.TryGetValue(tone, out argb);
    }
}
