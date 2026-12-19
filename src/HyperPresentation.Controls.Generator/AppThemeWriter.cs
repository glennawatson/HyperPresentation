// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>Writes the themes an <c>app.ui.json</c> describes as code that makes them.</summary>
internal static class AppThemeWriter
{
    /// <summary>The namespace of the theme types.</summary>
    private const string Theming = "global::HyperPresentation.Controls.Theming.";

    /// <summary>The start of a dictionary entry's type.</summary>
    private const string Pair = "global::System.Collections.Generic.KeyValuePair<string, ";

    /// <summary>Writes the property that holds the app's themes.</summary>
    /// <param name="code">The source.</param>
    /// <param name="themes">The themes the app changes.</param>
    internal static void Property(StringBuilder code, AppTheme[] themes)
    {
        _ = code.Append("    /// <summary>The built-in themes with the changes <c>app.ui.json</c> makes.</summary>\n")
            .Append("    public static ").Append(Theming).Append("ThemeSet Themes { get; } = ").Append(Theming).Append("ThemeSet.BuiltIn");
        foreach (var theme in themes)
        {
            _ = code.Append("\n        .With(").Append(Kind(theme.Kind)).Append(", new ").Append(Theming).Append("ThemeColors\n        {\n");
            Colors(code, theme);
            _ = code.Append("        })");
        }

        _ = code.Append(";\n\n");
    }

    /// <summary>Writes the window options the description sets: the palette, the themes, the density and the text size.</summary>
    /// <param name="code">The source.</param>
    /// <param name="app">The description.</param>
    internal static void Options(StringBuilder code, AppDescription app)
    {
        _ = code.Append(" { Themes = Themes, Palette = Themes.For(").Append(Kind(app.Theme)).Append(')');
        if (app.Density == "comfortable")
        {
            _ = code.Append(", Density = ").Append(Theming).Append("ControlDensity.Comfortable");
        }

        if (app.TextSize > 0)
        {
            _ = code.Append(", TextPoints = ").Append(app.TextSize);
        }

        _ = code.Append(" }");
    }

    /// <summary>Writes what one theme changes.</summary>
    /// <param name="code">The source.</param>
    /// <param name="theme">The theme.</param>
    private static void Colors(StringBuilder code, AppTheme theme)
    {
        const string Indent = "            ";
        if (theme.Accent is { } accent)
        {
            _ = code.Append(Indent).Append("Accent = ").Append(Number(accent)).Append(",\n");
        }

        foreach (var surface in theme.Surfaces)
        {
            _ = code.Append(Indent).Append(Pascal(surface.Name)).Append(" = new(").Append(Number(surface.Background)).Append(", ").Append(Number(surface.Foreground)).Append("),\n");
        }

        if (theme.Tones.Length > 0)
        {
            var tones = new List<string>();
            foreach (var tone in theme.Tones)
            {
                tones.Add($"new({Literal(tone.Name)}, {Number(tone.Argb)})");
            }

            _ = code.Append(Indent).Append("Tones = ").Append(Theming).Append("IconTones.Of(new ").Append(Pair).Append("uint>[] { ").Append(string.Join(", ", tones)).Append(" }),\n");
        }

        if (theme.Styles.Length == 0)
        {
            return;
        }

        var styles = new List<string>();
        foreach (var style in theme.Styles)
        {
            var radius = style.Radius?.ToString(CultureInfo.InvariantCulture) ?? "null";
            styles.Add(
                $"new({Literal(style.Name)}, new() {{ Background = {Number(style.Background)}, Foreground = {Number(style.Foreground)}, Accent = {Number(style.Accent)}, Radius = {radius} }})");
        }

        _ = code.Append(Indent).Append("Styles = ").Append(Theming).Append("ControlStyles.Of(new ").Append(Pair).Append(Theming).Append("ControlStyle>[] { ")
            .Append(string.Join(", ", styles)).Append(" }),\n");
    }

    /// <summary>Writes a theme's name as the value that names it in code.</summary>
    /// <param name="name">The name, such as <c>highContrast</c>.</param>
    /// <returns>The code.</returns>
    private static string Kind(string name) => $"{Theming}ThemeKind.{Pascal(name)}";

    /// <summary>Writes a name with its first letter in upper case.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name as a property has it.</returns>
    private static string Pascal(string name) => $"{char.ToUpperInvariant(name[0])}{name.Remove(0, 1)}";

    /// <summary>Writes a colour.</summary>
    /// <param name="argb">The colour, or <see langword="null"/> for none.</param>
    /// <returns>The code.</returns>
    private static string Number(uint? argb) => argb is { } value ? $"0x{value.ToString("X8", CultureInfo.InvariantCulture)}u" : "null";

    /// <summary>Writes a name as a string in code, with its quotation marks.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Literal(string name) => SymbolDisplay.FormatLiteral(name, true);
}
