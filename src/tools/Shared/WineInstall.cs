// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace HyperPresentation.Scripts;

/// <summary>The Wine build the tests run on.</summary>
/// <param name="Wine">The wine program: its name when the system's build is used, or its full path when one was chosen.</param>
/// <param name="WineServer">The wineserver program of the same build.</param>
/// <param name="Chosen"><see langword="true"/> when <c>HYPERPRESENTATION_WINE</c> or a Proton-GE folder picked the build instead of the system's.</param>
/// <param name="GraphicsLibraries">The DXVK and vkd3d-proton DLLs that ship with a Proton build, or none when the build has no such folders.</param>
internal sealed record WineInstall(string Wine, string WineServer, bool Chosen, string[] GraphicsLibraries)
{
    /// <summary>The name of the system's wine program.</summary>
    private const string SystemName = "wine";

    /// <summary>The name of the wineserver program, which sits beside the wine program.</summary>
    private const string ServerName = "wineserver";

    /// <summary>The start of a Proton-GE release name.</summary>
    private const string ReleasePrefix = "GE-Proton";

    /// <summary>The places a wine program sits inside a Wine or Proton folder, most likely first.</summary>
    private static readonly string[] ProgramPaths = [Path.Combine("files", "bin", "wine"), Path.Combine("dist", "bin", "wine"), Path.Combine("bin", "wine"), "wine"];

    /// <summary>The places Proton keeps DXVK and vkd3d-proton, inside the build's <c>lib/wine</c> folder.</summary>
    private static readonly string[] GraphicsPaths = [Path.Combine("dxvk", "x86_64-windows"), Path.Combine("vkd3d-proton", "x86_64-windows")];

    /// <summary>
    /// Finds the build the setting names. With no setting, it takes the newest Proton-GE build under the home folder's
    /// <c>.cache/hyperpresentation/proton-ge</c> and <c>.local/share/Steam/compatibilitytools.d</c>, and then the system's Wine.
    /// </summary>
    /// <param name="setting">The value of <c>HYPERPRESENTATION_WINE</c>: <c>wine</c> for the system's build, a wine program or a folder, or nothing.</param>
    /// <param name="home">The user's home folder.</param>
    /// <returns>The build.</returns>
    /// <exception cref="FileNotFoundException">The setting names no wine program, or the build has no wineserver.</exception>
    internal static WineInstall Find(string? setting, string home)
    {
        if (setting == SystemName)
        {
            return System();
        }

        if (string.IsNullOrWhiteSpace(setting))
        {
            var newest = NewestProtonGe(home);
            return newest is null ? System() : FromProgram(newest);
        }

        var path = Path.GetFullPath(setting);
        return FromProgram(File.Exists(path) ? path : FirstProgram(path));
    }

    /// <summary>Gets the system's Wine, which is found on the search path.</summary>
    /// <returns>The build.</returns>
    private static WineInstall System() => new(SystemName, ServerName, false, []);

    /// <summary>Finds the newest Proton-GE build in the folders ProtonPlus and the setup notes use. A tie keeps the first folder listed.</summary>
    /// <param name="home">The user's home folder.</param>
    /// <returns>The wine program of the newest build, or <see langword="null"/> when there is none.</returns>
    private static string? NewestProtonGe(string home)
    {
        string[] roots = [Path.Combine(home, ".cache", "hyperpresentation", "proton-ge"), Path.Combine(home, ".local", "share", "Steam", "compatibilitytools.d")];
        ProtonBuild? best = null;
        foreach (var root in roots)
        {
            var found = Directory.Exists(root) ? NewestIn(root) : null;
            if (found is not null && (best is null || Compare(found.Version, best.Version) > 0))
            {
                best = found;
            }
        }

        return best?.Program;
    }

    /// <summary>Finds the newest Proton-GE build in one folder.</summary>
    /// <param name="root">The folder that holds the builds.</param>
    /// <returns>The build, or <see langword="null"/> when the folder holds none.</returns>
    private static ProtonBuild? NewestIn(string root)
    {
        ProtonBuild? best = null;
        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            var candidate = BuildIn(folder);
            if (candidate is not null && (best is null || Compare(candidate.Version, best.Version) > 0))
            {
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>Reads a Proton-GE build from a folder.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The build, or <see langword="null"/> when the folder is no Proton-GE build or holds no wine program.</returns>
    private static ProtonBuild? BuildIn(string folder)
    {
        var name = ReleaseName(folder);
        var program = name is null ? null : ProgramIn(folder);
        return name is null || program is null ? null : new ProtonBuild(program, NameNumbers(name));
    }

    /// <summary>Reads the release name of a Proton-GE folder: its own name, or the name in its <c>version</c> file for ProtonPlus's "Proton-GE Latest".</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The name that starts with <c>GE-Proton</c>, or <see langword="null"/> when the folder is no Proton-GE build.</returns>
    private static string? ReleaseName(string folder)
    {
        var name = Path.GetFileName(folder);
        if (name.StartsWith(ReleasePrefix, StringComparison.Ordinal))
        {
            return name;
        }

        var versionFile = Path.Combine(folder, "version");
        if (!File.Exists(versionFile))
        {
            return null;
        }

        var text = File.ReadAllText(versionFile).AsSpan().Trim();
        var last = text[(text.LastIndexOfAny(' ', '\n') + 1)..].ToString();
        return last.StartsWith(ReleasePrefix, StringComparison.Ordinal) ? last : null;
    }

    /// <summary>Finds the wine program of a build folder, or of a folder one level down, which is how the downloaded archive unpacks.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The path of the wine program, or <see langword="null"/>.</returns>
    private static string? ProgramIn(string folder)
    {
        var direct = ProgramAt(folder);
        if (direct is not null)
        {
            return direct;
        }

        foreach (var nested in Directory.EnumerateDirectories(folder))
        {
            var program = ProgramAt(nested);
            if (program is not null)
            {
                return program;
            }
        }

        return null;
    }

    /// <summary>Finds the wine program directly inside a folder.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The path of the wine program, or <see langword="null"/>.</returns>
    private static string? ProgramAt(string folder)
    {
        foreach (var candidate in ProgramPaths)
        {
            var program = Path.Combine(folder, candidate);
            if (File.Exists(program))
            {
                return program;
            }
        }

        return null;
    }

    /// <summary>Reads the numbers of a release name, so <c>GE-Proton11-19</c> gives 11 and 19.</summary>
    /// <param name="name">The release name.</param>
    /// <returns>The numbers, in order.</returns>
    private static List<int> NameNumbers(string name)
    {
        List<int> numbers = [];
        var start = -1;
        for (var i = 0; i <= name.Length; i++)
        {
            var digit = i < name.Length && char.IsAsciiDigit(name[i]);
            if (digit && start < 0)
            {
                start = i;
            }
            else if (!digit && start >= 0)
            {
                numbers.Add(int.Parse(name.AsSpan(start, i - start), CultureInfo.InvariantCulture));
                start = -1;
            }
        }

        return numbers;
    }

    /// <summary>Compares two lists of release numbers, the first number first.</summary>
    /// <param name="left">The first list.</param>
    /// <param name="right">The second list.</param>
    /// <returns>Positive when the first is newer, negative when the second is, and 0 when they are the same.</returns>
    private static int Compare(List<int> left, List<int> right)
    {
        var count = Math.Max(left.Count, right.Count);
        for (var i = 0; i < count; i++)
        {
            var difference = NumberAt(left, i).CompareTo(NumberAt(right, i));
            if (difference != 0)
            {
                return difference;
            }
        }

        return 0;
    }

    /// <summary>Reads one number of a release name, with 0 past its end.</summary>
    /// <param name="numbers">The numbers.</param>
    /// <param name="index">The place.</param>
    /// <returns>The number.</returns>
    private static int NumberAt(List<int> numbers, int index) => index < numbers.Count ? numbers[index] : 0;

    /// <summary>Makes the build record of a wine program.</summary>
    /// <param name="wine">The full path of the wine program.</param>
    /// <returns>The build.</returns>
    /// <exception cref="FileNotFoundException">The build has no wineserver.</exception>
    private static WineInstall FromProgram(string wine)
    {
        var programs = Path.GetDirectoryName(wine) ?? throw new FileNotFoundException($"There is no folder for {wine}.");
        var server = Path.Combine(programs, ServerName);
        if (!File.Exists(server))
        {
            throw new FileNotFoundException($"There is no wineserver beside {wine}.");
        }

        return new(wine, server, true, GraphicsIn(Path.GetFullPath(Path.Combine(programs, "..", "lib", "wine"))));
    }

    /// <summary>Finds the wine program inside a folder.</summary>
    /// <param name="folder">The Wine or Proton folder.</param>
    /// <returns>The path of the wine program.</returns>
    /// <exception cref="FileNotFoundException">The folder holds none.</exception>
    private static string FirstProgram(string folder) =>
        ProgramAt(folder) ?? throw new FileNotFoundException($"HYPERPRESENTATION_WINE names no wine program: {folder}");

    /// <summary>Lists the DXVK and vkd3d-proton DLLs of a build, when it has both.</summary>
    /// <param name="libraries">The build's <c>lib/wine</c> folder.</param>
    /// <returns>The DLLs, or none when either folder is missing.</returns>
    private static string[] GraphicsIn(string libraries)
    {
        List<string> found = [];
        foreach (var candidate in GraphicsPaths)
        {
            var folder = Path.Combine(libraries, candidate);
            if (!Directory.Exists(folder))
            {
                return [];
            }

            found.AddRange(Directory.EnumerateFiles(folder, "*.dll"));
        }

        return [.. found];
    }

    /// <summary>A Proton-GE build found on disk.</summary>
    /// <param name="Program">The wine program.</param>
    /// <param name="Version">The numbers of the release name.</param>
    private sealed record ProtonBuild(string Program, List<int> Version);
}
