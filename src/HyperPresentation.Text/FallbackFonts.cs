// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Text;

/// <summary>
/// Finds a font on the system for a character the bundled screen font lacks, such as Chinese, Arabic or Thai. Font files are
/// read only when such a character first appears, the likeliest ones first, and a font that helped is kept for the next time.
/// Everything here runs on the window thread.
/// </summary>
[DebuggerDisplay("FallbackFonts: {_kept.Count} kept, {_read} files read")]
public sealed class FallbackFonts
{
    /// <summary>The bits of a code point that tell characters of one small block apart. A font that has one character of a block usually has the rest.</summary>
    private const int BlockShift = 7;

    /// <summary>The most font files read to find one character.</summary>
    private const int FilesPerSearch = 48;

    /// <summary>The most font files read in all, so a system with thousands of fonts cannot stall the window again and again.</summary>
    private const int FilesInAll = 320;

    /// <summary>The most characters remembered as having no font, before the memory is cleared.</summary>
    private const int MissingLimit = 4096;

    /// <summary>The fonts that ship with the app, for scripts no installed font has.</summary>
    private readonly BundledScriptFonts _scripts = new();

    /// <summary>The fonts that have helped so far.</summary>
    private readonly List<FontFace> _kept = [];

    /// <summary>The first font found to have a character of each block.</summary>
    private readonly Dictionary<int, FontFace> _byBlock = [];

    /// <summary>The characters no font was found for.</summary>
    private readonly HashSet<int> _missing = [];

    /// <summary>The font files that were kept, so they are not read again.</summary>
    private readonly HashSet<string> _keptFiles = [with(StringComparer.Ordinal)];

    /// <summary>The folders searched for font files.</summary>
    private readonly string[] _folders;

    /// <summary>The font files in the folders, likeliest first; listed the first time a font is looked for.</summary>
    private string[]? _files;

    /// <summary>How many font files have been read.</summary>
    private int _read;

    /// <summary>Initializes a new instance of the <see cref="FallbackFonts"/> class that searches the system's font folders.</summary>
    public FallbackFonts()
        : this(FontFolders())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FallbackFonts"/> class that searches some folders.</summary>
    /// <param name="folders">The folders, which may not all exist.</param>
    /// <exception cref="ArgumentNullException"><paramref name="folders"/> is <see langword="null"/>.</exception>
    public FallbackFonts(string[] folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        _folders = folders;
    }

    /// <summary>Lists the folders that systems keep fonts in. Every system's are listed, and the search skips those that are not there.</summary>
    /// <param name="places">The user's folders the font folders are found from.</param>
    /// <returns>
    /// The folders, each once, which may not all exist. A path that is not fully qualified on the running system is left out, so Windows
    /// never searches a folder such as <c>/usr/share/fonts</c> at the root of the current drive, which any user could make.
    /// </returns>
    public static string[] FontFolders(FontPlaces places)
    {
        ReadOnlySpan<string> candidates =
        [
            places.SystemFonts,
            Path.Combine(places.LocalData, "Microsoft", "Windows", "Fonts"),
            "/System/Library/Fonts",
            "/Library/Fonts",
            Path.Combine(places.Home, "Library", "Fonts"),
            "/usr/share/fonts",
            "/usr/local/share/fonts",
            Path.Combine(places.Home, ".local", "share", "fonts"),
            Path.Combine(places.Home, ".fonts"),
        ];
        var folders = new List<string>(candidates.Length);
        foreach (var folder in candidates)
        {
            if (Path.IsPathFullyQualified(folder) && !folders.Contains(folder))
            {
                folders.Add(folder);
            }
        }

        return [.. folders];
    }

    /// <summary>Finds a system font that has a character.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The font, or <see langword="null"/> when none was found.</returns>
    public FontFace? Find(Rune rune)
    {
        // A character no font was found for stays without one, even once its block keeps a font that has it, as a later search can
        // find such a font after this one ran out of files to read. Otherwise the same text would measure differently the next time.
        if (_missing.Contains(rune.Value))
        {
            return null;
        }

        if (_byBlock.TryGetValue(rune.Value >> BlockShift, out var known) && known.Has(rune))
        {
            return known;
        }

        var found = FindKept(rune) ?? Search(rune) ?? Bundled(rune);
        if (found is null)
        {
            if (_missing.Count >= MissingLimit)
            {
                _missing.Clear();
            }

            _ = _missing.Add(rune.Value);
            return null;
        }

        // The block keeps the first font found for it. Replacing it would move characters already drawn in that font to another
        // font that also has them, so the same text would measure differently from one call to the next.
        _ = _byBlock.TryAdd(rune.Value >> BlockShift, found);
        return found;
    }

    /// <summary>Lists the folders the system keeps fonts in.</summary>
    /// <returns>The folders, which may not all exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string[] FontFolders() =>
        FontFolders(new(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)));

    /// <summary>Finds the font that ships with the app for a character, when no installed font has it, and keeps it.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The font, or <see langword="null"/> when none has the character.</returns>
    private FontFace? Bundled(Rune rune)
    {
        if (_scripts.Open(rune.Value) is not { } font)
        {
            return null;
        }

        _kept.Add(font);
        return font;
    }

    /// <summary>Looks through the fonts that have helped before.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The font, or <see langword="null"/>.</returns>
    private FontFace? FindKept(Rune rune)
    {
        foreach (var font in _kept)
        {
            if (font.Has(rune))
            {
                return font;
            }
        }

        return null;
    }

    /// <summary>Reads system font files, likeliest first, until one has a character or the search has read enough.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The font, or <see langword="null"/>.</returns>
    private FontFace? Search(Rune rune)
    {
        var files = _files ??= InstalledFontFiles.ListFiles(_folders);
        var budget = FilesPerSearch;

        // Fonts named for the character's script come first, so the general search rarely has to run.
        foreach (var name in ScriptFontNames.For(rune.Value))
        {
            if (SearchFiles(files, name, rune, ref budget) is { } named)
            {
                return named;
            }
        }

        return SearchFiles(files, null, rune, ref budget);
    }

    /// <summary>Reads font files in order until one has a character or the search has read enough.</summary>
    /// <param name="files">The system's font files, likeliest first.</param>
    /// <param name="name">A part the file name must contain, or <see langword="null"/> for any file.</param>
    /// <param name="rune">The character.</param>
    /// <param name="budget">The files this search may still read.</param>
    /// <returns>The font, or <see langword="null"/>.</returns>
    private FontFace? SearchFiles(string[] files, string? name, Rune rune, ref int budget)
    {
        foreach (var file in files)
        {
            if (budget <= 0 || _read >= FilesInAll)
            {
                return null;
            }

            if (_keptFiles.Contains(file) || (name is not null && !Path.GetFileName(file).Contains(name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            budget--;
            _read++;
            if (InstalledFontFiles.OpenFor(file, rune) is not { } font)
            {
                continue;
            }

            _kept.Add(font);
            _ = _keptFiles.Add(file);
            return font;
        }

        return null;
    }
}
