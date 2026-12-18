// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons;

/// <summary>
/// Loads image icons while the program runs, for a project that opted out of baking with <c>HyperPresentationBakeIcons</c> set to
/// <c>false</c>. Nothing calls it unless the program does: a project that bakes never reaches it, and the end point's loader itself
/// reads only baked bytes. Each call converts the sources into the end point's baked format and returns a screen that the window's
/// <see cref="IconSet"/> opens like a baked one, so what it loads goes when the screen goes and is kept nowhere else.
/// </summary>
public static class RuntimeIcons
{
    /// <summary>Converts icon sources to the format of an end point and returns the screen that holds them.</summary>
    /// <param name="screen">The screen's name, as the layout's class names it.</param>
    /// <param name="target">The end point the window runs on.</param>
    /// <param name="icons">The icons, each with its source bytes.</param>
    /// <param name="cancellationToken">Cancels the conversion.</param>
    /// <returns>The screen, which an <see cref="IconSet"/> opens.</returns>
    /// <exception cref="ArgumentException">The end point is <see cref="BakeTarget.None"/>, an icon has no name, or two icons have one name.</exception>
    /// <exception cref="InvalidDataException">A source is empty, cannot be decoded, or is asked for what it cannot give.</exception>
    public static BakedScreen Load(string screen, BakeTarget target, IReadOnlyList<RuntimeIcon> icons, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(screen);
        ArgumentNullException.ThrowIfNull(icons);
        if (target == BakeTarget.None)
        {
            throw new ArgumentException("The end point must be Vulkan, Direct3D12 or Metal.", nameof(target));
        }

        var names = new string[icons.Count];
        var baked = new byte[icons.Count][];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < baked.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var icon = icons[i];
            ArgumentException.ThrowIfNullOrEmpty(icon.Name);
            if (!seen.Add(icon.Name))
            {
                throw new ArgumentException($"The icon \"{icon.Name}\" is given twice.", nameof(icons));
            }

            var declaration = new IconDeclaration(icon.Name, icon.Name, icon.Kind, icon.Tint, icon.Sizes, 0, 0);
            var result = IconBaker.Bake(icon.Source, declaration, target, cancellationToken);
            if (result.Status != BakeStatus.Baked)
            {
                throw new InvalidDataException($"The icon \"{icon.Name}\" cannot be loaded: {result.Message}");
            }

            names[i] = icon.Name;
            baked[i] = result.Bytes;
        }

        return new(screen, target, names, index => baked[index]);
    }

    /// <summary>Reads icon files and converts them to the format of an end point.</summary>
    /// <param name="screen">The screen's name, as the layout's class names it.</param>
    /// <param name="target">The end point the window runs on.</param>
    /// <param name="files">The icons, each with the file its source is in.</param>
    /// <param name="cancellationToken">Cancels the reading and the conversion.</param>
    /// <returns>The screen, which an <see cref="IconSet"/> opens.</returns>
    /// <exception cref="ArgumentException">The end point is <see cref="BakeTarget.None"/>, an icon has no name or file, or two icons have one name.</exception>
    /// <exception cref="InvalidDataException">A source is empty, cannot be decoded, or is asked for what it cannot give.</exception>
    /// <exception cref="IOException">A file cannot be read.</exception>
    public static async Task<BakedScreen> LoadAsync(string screen, BakeTarget target, IReadOnlyList<RuntimeIconFile> files, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(files);
        var icons = new RuntimeIcon[files.Count];
        for (var i = 0; i < icons.Length; i++)
        {
            ArgumentException.ThrowIfNullOrEmpty(files[i].Path);
            var bytes = await File.ReadAllBytesAsync(files[i].Path, cancellationToken).ConfigureAwait(false);
            icons[i] = new(files[i].Name, bytes, files[i].Kind, files[i].Tint, files[i].Sizes);
        }

        return Load(screen, target, icons, cancellationToken);
    }
}
