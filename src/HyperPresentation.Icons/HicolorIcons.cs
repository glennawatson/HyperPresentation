// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>
/// Writes an app's icons as the freedesktop Icon Theme Specification lays out the hicolor theme
/// (<see href="https://specifications.freedesktop.org/icon-theme/latest/"/>): a PNG for each size under
/// <c>share/icons/hicolor/NxN/apps</c>, and the SVG, when the source is one, under <c>scalable/apps</c>.
/// </summary>
public static class HicolorIcons
{
    /// <summary>The folder of the theme, relative to the folder installed into.</summary>
    private const string Theme = "share/icons/hicolor";

    /// <summary>The sizes written, which never change.</summary>
    private static readonly int[] StandardSizes = [16, 22, 24, 32, 48, 64, 128, 256, 512];

    /// <summary>Gets the sizes written.</summary>
    /// <returns>The sizes, smallest first, in an array the caller owns.</returns>
    public static int[] Sizes() => [.. StandardSizes];

    /// <summary>Makes the theme's files.</summary>
    /// <param name="art">The art.</param>
    /// <param name="applicationId">The app's id, which names each file.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files, with paths relative to the folder installed into.</returns>
    public static IconThemeFile[] Files(AppIconArt art, string applicationId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);
        DesktopEntry.RequireApplicationId(applicationId);
        var files = new List<IconThemeFile>(StandardSizes.Length + 1);
        foreach (var size in StandardSizes)
        {
            files.Add(new($"{Theme}/{size}x{size}/apps/{applicationId}.png", AppIconArt.Png(art, size, cancellationToken)));
        }

        if (art.Picture is null)
        {
            files.Add(new($"{Theme}/scalable/apps/{applicationId}.svg", art.Document.ToArray()));
        }

        return [.. files];
    }
}
