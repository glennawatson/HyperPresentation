// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.App.Description;

/// <summary>Reads what an app changes about the built-in themes: the <c>themes</c> of <c>app.ui.json</c>.</summary>
public static class AppThemeReader
{
    /// <summary>The largest corner radius a style may ask for.</summary>
    private const int MostRadius = 64;

    /// <summary>The themes an app can change.</summary>
    private static readonly string[] AllKinds = ["light", "dark", "highContrast", "highContrastDark"];

    /// <summary>The surfaces whose colours an app can change.</summary>
    private static readonly string[] AllSurfaces = ["window", "button", "view", "header", "selection", "tooltip"];

    /// <summary>Gets the names of the themes an app can change.</summary>
    public static IReadOnlyList<string> Kinds => AllKinds;

    /// <summary>Reads the themes.</summary>
    /// <param name="themes">The node that holds one object for each theme.</param>
    /// <returns>The themes the app changes.</returns>
    public static AppTheme[] Read(AppObject themes)
    {
        var read = new List<AppTheme>();
        foreach (var kind in AllKinds)
        {
            if (themes.Peek(kind) is not null)
            {
                read.Add(Theme(kind, themes.Child(kind)));
            }
        }

        themes.Finish();
        return [.. read];
    }

    /// <summary>Reads one theme.</summary>
    /// <param name="kind">The theme's name.</param>
    /// <param name="node">The node.</param>
    /// <returns>The theme.</returns>
    private static AppTheme Theme(string kind, AppObject node)
    {
        var surfaces = new List<AppSurface>();
        foreach (var name in AllSurfaces)
        {
            if (node.Peek(name) is null)
            {
                continue;
            }

            var surface = node.Child(name);
            surfaces.Add(new(name, surface.Color("background"), surface.Color("foreground")));
            surface.Finish();
        }

        var tones = Tones(node.Child("tones"));
        var styles = Styles(node.Child("styles"));
        var theme = new AppTheme { Kind = kind, Accent = node.Color("accent"), Surfaces = [.. surfaces], Tones = tones, Styles = styles };
        node.Finish();
        return theme;
    }

    /// <summary>Reads the colours of icons.</summary>
    /// <param name="node">The node, whose names are the tones.</param>
    /// <returns>The tones.</returns>
    private static AppTone[] Tones(AppObject node)
    {
        var tones = new List<AppTone>();
        foreach (var name in node.Names())
        {
            if (node.Color(name) is { } argb)
            {
                tones.Add(new(name, argb));
            }
        }

        return [.. tones];
    }

    /// <summary>Reads the styles.</summary>
    /// <param name="node">The node, whose names are the styles.</param>
    /// <returns>The styles.</returns>
    private static AppStyle[] Styles(AppObject node)
    {
        var styles = new List<AppStyle>();
        foreach (var name in node.Names())
        {
            var style = node.Child(name);
            styles.Add(new(name, style.Color("background"), style.Color("foreground"), style.Color("accent"), style.Whole("radius", 0, MostRadius)));
            style.Finish();
        }

        return [.. styles];
    }
}
