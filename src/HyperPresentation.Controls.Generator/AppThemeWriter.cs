// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using HyperPresentation.App.Description;
using HyperPresentation.Controls.Generator.CodeGeneration;

namespace HyperPresentation.Controls.Generator;

/// <summary>Writes the themes an <c>app.ui.json</c> describes as code that makes them.</summary>
internal static class AppThemeWriter
{
    /// <summary>The namespace of the theme types.</summary>
    private const string Theming = "global::HyperPresentation.Controls.Theming.";

    /// <summary>The start of a dictionary entry's type.</summary>
    private const string Pair = "global::System.Collections.Generic.KeyValuePair<string, ";

    /// <summary>Writes the property that holds the app's themes.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="themes">The themes the app changes.</param>
    internal static void Property(SourceWriter writer, AppTheme[] themes)
    {
        _ = writer.Summary("The built-in themes with the changes <c>app.ui.json</c> makes.")
            .Append("public static ").Append(Theming).Append("ThemeSet Themes { get; } = ").Append(Theming).Append("ThemeSet.BuiltIn").Indent();
        foreach (var theme in themes)
        {
            _ = writer.EndLine().Append(".With(").Append(Kind(theme.Kind)).Append(", new ").Append(Theming).OpenType("ThemeColors");
            Colors(writer, theme);
            _ = writer.Outdent().Append("})");
        }

        _ = writer.Outdent().Line(";").BlankLine();
    }

    /// <summary>Writes the window options the description sets: the palette, the themes, the density and the text size.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    internal static void Options(SourceWriter writer, AppDescription app)
    {
        _ = writer.Append(" { Themes = Themes, Palette = Themes.For(").Append(Kind(app.Theme)).Append(')');
        if (app.Density == "comfortable")
        {
            _ = writer.Append(", Density = ").Append(Theming).Append("ControlDensity.Comfortable");
        }

        if (app.TextSize > 0)
        {
            _ = writer.Append(", TextPoints = ").Append(app.TextSize.ToString(CultureInfo.InvariantCulture));
        }

        _ = writer.Append(" }");
    }

    /// <summary>Writes what one theme changes.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="theme">The theme.</param>
    private static void Colors(SourceWriter writer, AppTheme theme)
    {
        if (theme.Accent is { } accent)
        {
            _ = writer.Append("Accent = ").Append(Number(accent)).Line(",");
        }

        foreach (var surface in theme.Surfaces)
        {
            _ = writer.Append(Names.Pascal(surface.Name)).Append(" = new(").Append(Number(surface.Background)).Append(", ").Append(Number(surface.Foreground)).Line("),");
        }

        if (theme.Tones.Length > 0)
        {
            _ = writer.Append("Tones = ").Append(Theming).Append("IconTones.Of(new ").Append(Pair).Append("uint>[] { ")
                .AppendJoined(", ", Array.ConvertAll(theme.Tones, static tone => $"new({Names.Literal(tone.Name)}, {Number(tone.Argb)})")).Line(" }),");
        }

        if (theme.Styles.Length > 0)
        {
            _ = writer.Append("Styles = ").Append(Theming).Append("ControlStyles.Of(new ").Append(Pair).Append(Theming).Append("ControlStyle>[] { ")
                .AppendJoined(", ", Array.ConvertAll(theme.Styles, Style)).Line(" }),");
        }
    }

    /// <summary>Writes a named style.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The code.</returns>
    private static string Style(AppStyle style) =>
        $"new({Names.Literal(style.Name)}, new() {{ Background = {Number(style.Background)}, Foreground = {Number(style.Foreground)}, "
        + $"Accent = {Number(style.Accent)}, Radius = {style.Radius?.ToString(CultureInfo.InvariantCulture) ?? "null"} }})";

    /// <summary>Writes a theme's name as the value that names it in code.</summary>
    /// <param name="name">The name, such as <c>highContrast</c>.</param>
    /// <returns>The code.</returns>
    private static string Kind(string name) => $"{Theming}ThemeKind.{Names.Pascal(name)}";

    /// <summary>Writes a colour.</summary>
    /// <param name="argb">The colour, or <see langword="null"/> for none.</param>
    /// <returns>The code.</returns>
    private static string Number(uint? argb) => argb is { } value ? $"0x{value.ToString("X8", CultureInfo.InvariantCulture)}u" : "null";
}
