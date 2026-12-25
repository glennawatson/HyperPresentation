// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.BrowserRun;

/// <summary>
/// Checks what the build baked for the page as it bakes an app's: the web app manifest and the page's icons, which the browser is
/// served from the web root, and a layout's icons, which the program reads from its own image.
/// </summary>
internal static class BakedAppChecks
{
    /// <summary>The status of a file that was served.</summary>
    private const string Served = "200";

    /// <summary>The first bytes of an ICO file, in hexadecimal: reserved zero, then type one.</summary>
    private const string IcoStart = "00000100";

    /// <summary>The bytes read of an ICO file: its reserved word and its type.</summary>
    private const int IcoBytes = 4;

    /// <summary>The first bytes of a PNG file, in hexadecimal.</summary>
    private const string PngStart = "89504e470d0a1a0a";

    /// <summary>The bytes read of a PNG file: its signature and its first chunk's length, name and width.</summary>
    private const int PngBytes = 20;

    /// <summary>The hexadecimal digits before a PNG's width, which is its last four bytes read.</summary>
    private const int PngWidthAt = 32;

    /// <summary>The smaller of the icons a web app manifest names.</summary>
    private const int SmallIcon = 192;

    /// <summary>The start of the name of a baked icon in the program's image.</summary>
    private const string BakedPrefix = "HyperPresentation.Icons.";

    /// <summary>The end of the name of a baked icon in the program's image.</summary>
    private const string BakedSuffix = ".hpic";

    /// <summary>The icons the baked layout declares.</summary>
    private const int DeclaredIcons = 2;

    /// <summary>Asks the page's server for the manifest and the icons, and finds each what a browser reads.</summary>
    /// <returns>A task that completes when each was read.</returns>
    internal static async Task ServesAppFilesAsync()
    {
        var favicon = await PageMethods.FetchStartAsync("favicon.ico", IcoBytes);
        Expect.That(favicon == $"{Served} {IcoStart}", $"favicon.ico should be served as an ICO file, but gave: {favicon}");
        var icon = await PageMethods.FetchStartAsync($"icons/icon-{SmallIcon}.png", PngBytes);
        Expect.That(icon.StartsWith($"{Served} {PngStart}", StringComparison.Ordinal), $"The manifest's icon should be served as a PNG file, but gave: {icon}");
        var width = int.Parse(icon.AsSpan(Served.Length + 1 + PngWidthAt), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        Expect.That(width == SmallIcon, $"The manifest's {SmallIcon} pixel icon is {width} pixels wide.");
        var touch = await PageMethods.FetchStartAsync("apple-touch-icon.png", PngBytes);
        Expect.That(touch.StartsWith($"{Served} {PngStart}", StringComparison.Ordinal), $"The home screen icon should be served as a PNG file, but gave: {touch}");

        var text = await PageMethods.FetchTextAsync(PageMethods.LinkedAddress("manifest"));
        using var manifest = JsonDocument.Parse(text);
        var root = manifest.RootElement;
        Expect.That(root.GetProperty("name").GetString() == "HyperPresentation IconTests", $"The manifest should name the app as its description does, but holds: {text}");
        var first = root.GetProperty("icons")[0];
        Expect.That(first.GetProperty("src").GetString() == $"icons/icon-{SmallIcon}.png", "The manifest should name the icon the build baked.");
        Expect.That(PageMethods.LinkedAddress("icon").Length > 0, "The page should name its icon.");
    }

    /// <summary>Starts the worker the build wrote, loads the manifest through it, and gets the manifest back with the network down.</summary>
    /// <returns>A task that completes when the worker's copy was read.</returns>
    internal static async Task WorksWithoutNetworkAsync()
    {
        var kept = await PageMethods.KeptWithoutNetworkAsync("manifest.webmanifest", "favicon.ico?never-loaded");
        Expect.That(kept == "kept", $"The worker should give a loaded file back with the network down, but: {kept}");
    }

    /// <summary>Reads the layout's baked icons from the program's own image and opens them as a screen does.</summary>
    /// <returns>A task that completes when the icons were read.</returns>
    internal static Task LoadsBakedIconsAsync()
    {
        var assembly = typeof(BakedAppChecks).Assembly;
        var ids = new List<string>();
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (name.StartsWith(BakedPrefix, StringComparison.Ordinal) && name.EndsWith(BakedSuffix, StringComparison.Ordinal))
            {
                ids.Add(name[BakedPrefix.Length..^BakedSuffix.Length]);
            }
        }

        Expect.That(ids.Count == DeclaredIcons, $"The build should have baked the layout's {DeclaredIcons} icons into the program, but it holds {ids.Count}.");

        // The window draws with WebGL 2 or WebGPU, and both read the bake the build made for a browser.
        var target = BakeTargets.ForBackend(RenderBackendKind.WebGl);
        using var set = new IconSet(target);
        string[] names = [.. ids];
        using var lease = set.Open(new("Sample.HubView", target, names, BakedResources.Source(assembly, names)));
        foreach (var id in names)
        {
            Expect.That(set.TryGet(id, out var image) && !image.Levels.IsEmpty, $"The baked icon {id} should open with its sizes.");
        }

        return Task.CompletedTask;
    }
}
