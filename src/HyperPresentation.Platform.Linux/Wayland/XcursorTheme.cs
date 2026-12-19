// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Reads pointer pictures from the desktop's cursor theme, for a compositor that cannot be asked for a pointer by shape. The files
/// are in the Xcursor format, read here so that no cursor library is needed.
/// </summary>
[DebuggerDisplay("XcursorTheme: {_name}, {_size} pixels")]
internal sealed class XcursorTheme
{
    /// <summary>The widest and tallest picture taken.</summary>
    internal const int LargestSide = 512;

    /// <summary>The pointer size when the desktop names none.</summary>
    private const int DefaultSize = 24;

    /// <summary>The names each cursor goes by, the newer first, in the order of <see cref="PointerCursor"/>.</summary>
    private static readonly string[][] Names =
    [
        ["default", "left_ptr"],
        ["default", "left_ptr"],
        ["pointer", "hand2", "hand1"],
        ["crosshair", "cross"],
        ["text", "xterm"],
        ["move", "fleur"],
        ["ew-resize", "sb_h_double_arrow"],
        ["ns-resize", "sb_v_double_arrow"],
    ];

    /// <summary>The folders themes are looked for in.</summary>
    private readonly string[] _roots;

    /// <summary>The theme's name.</summary>
    private readonly string _name;

    /// <summary>The pointer size in the compositor's units.</summary>
    private readonly int _size;

    /// <summary>Initializes a new instance of the <see cref="XcursorTheme"/> class.</summary>
    /// <param name="roots">The folders themes are looked for in.</param>
    /// <param name="name">The theme's name.</param>
    /// <param name="size">The pointer size.</param>
    internal XcursorTheme(string[] roots, string name, int size)
    {
        _roots = roots;
        _name = name;
        _size = size is > 0 and <= LargestSide ? size : DefaultSize;
    }

    /// <summary>Makes the theme the desktop's variables name.</summary>
    /// <returns>The theme.</returns>
    internal static XcursorTheme FromEnvironment()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var paths = Environment.GetEnvironmentVariable("XCURSOR_PATH") is { Length: > 0 } path
            ? path.Split(':', StringSplitOptions.RemoveEmptyEntries)
            : [Path.Combine(home, ".local/share/icons"), Path.Combine(home, ".icons"), "/usr/share/icons", "/usr/share/pixmaps"];
        var name = Environment.GetEnvironmentVariable("XCURSOR_THEME") is { Length: > 0 } theme ? theme : "default";
        _ = int.TryParse(Environment.GetEnvironmentVariable("XCURSOR_SIZE"), out var size);
        return new(paths, name, size);
    }

    /// <summary>Reads the picture of a cursor nearest to the size wanted.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="scale">Device pixels for each of the compositor's units, a whole number.</param>
    /// <returns>The picture, or <see langword="null"/> when no theme has one.</returns>
    internal XcursorImage? Load(PointerCursor cursor, int scale)
    {
        var names = Names[(uint)cursor < (uint)Names.Length ? (int)cursor : 0];
        var themes = new List<string> { _name };
        for (var at = 0; at < themes.Count; at++)
        {
            foreach (var root in _roots)
            {
                var folder = Path.Combine(root, themes[at]);
                if (XcursorFiles.LoadFrom(folder, names, _size * scale) is { } image)
                {
                    return image;
                }

                XcursorFiles.FollowInherited(folder, themes);
            }

            // Every theme ends at the default one, which most systems point at the desktop's choice.
            XcursorFiles.AddTheme(themes, "default");
        }

        return null;
    }
}
