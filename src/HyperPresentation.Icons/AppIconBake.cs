// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons;

/// <summary>The work of the build's bake of an app's icon: writes the files one end point's system asks for.</summary>
public static class AppIconBake
{
    /// <summary>The folder of the files that go beside the built program.</summary>
    private const string InstallName = "install";

    /// <summary>The folder of the files that go in a page's web root.</summary>
    private const string WebName = "web";

    /// <summary>The name of the window icon's pixels written for Linux.</summary>
    private const string WindowIconName = "window.argb";

    /// <summary>The name of the icon file written for Windows.</summary>
    private const string IcoName = "app.ico";

    /// <summary>Bakes the app's icon for one end point.</summary>
    /// <param name="request">What to bake.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The files written.</returns>
    /// <exception cref="ArgumentException">The end point is not one of <see cref="EndPoints"/>.</exception>
    /// <exception cref="InvalidDataException">The source is not a picture the codecs read.</exception>
    public static AppIconFiles Run(AppIconRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var target = EndPoints.TargetOf(request.EndPoint);
        if (target == BakeTarget.None)
        {
            var names = $"{EndPoints.Linux}, {EndPoints.Windows}, {EndPoints.Apple} or {EndPoints.Browser}";
            throw new ArgumentException($"\"{request.EndPoint}\" is not an end point: use {names}.", nameof(request));
        }

        var art = AppIconArt.Read(File.ReadAllBytes(request.Source), cancellationToken);

        // A browser shares the format of its layout icons with Linux, but its app icon is a page's, not a desktop's.
        if (EndPoints.IsBrowser(request.EndPoint))
        {
            return Browser(art, Path.Combine(request.OutputDirectory, EndPoints.Browser), cancellationToken);
        }

        var folder = Path.Combine(request.OutputDirectory, EndPoints.NameOf(target));
        _ = Directory.CreateDirectory(folder);
        return EndPoints.NameOf(target) switch
        {
            var name when name == EndPoints.Windows => Windows(art, folder, cancellationToken),
            var name when name == EndPoints.Apple => Apple(art, folder, request.ApplicationId, cancellationToken),
            _ => Linux(art, folder, request, cancellationToken),
        };
    }

    /// <summary>Writes a file unless it already holds the bytes, so a build whose output did not change leaves it as it was.</summary>
    /// <param name="path">The file.</param>
    /// <param name="bytes">The bytes.</param>
    internal static void WriteChanged(string path, byte[] bytes)
    {
        if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
        {
            File.WriteAllBytes(path, bytes);
        }
    }

    /// <summary>Writes the icons a browser asks of a page, laid out as they are served from the web root.</summary>
    /// <param name="art">The art.</param>
    /// <param name="folder">The end point's folder.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files.</returns>
    private static AppIconFiles Browser(AppIconArt art, string folder, CancellationToken cancellationToken)
    {
        var web = Path.Combine(folder, WebName);
        foreach (var file in WebIcons.Files(art, cancellationToken))
        {
            var path = Path.Combine(web, file.Path);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteChanged(path, file.Bytes);
        }

        return new(string.Empty, string.Empty, string.Empty, string.Empty) { WebDirectory = web };
    }

    /// <summary>Writes the icon Windows takes from the executable.</summary>
    /// <param name="art">The art.</param>
    /// <param name="folder">The end point's folder.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files.</returns>
    private static AppIconFiles Windows(AppIconArt art, string folder, CancellationToken cancellationToken)
    {
        var icon = Path.Combine(folder, IcoName);
        WriteChanged(icon, IcoFile.Write(art, cancellationToken));
        return new(icon, string.Empty, string.Empty, string.Empty);
    }

    /// <summary>Writes the icon file of the app bundle, which the app also reads to set its Dock icon when it runs outside one.</summary>
    /// <param name="art">The art.</param>
    /// <param name="folder">The end point's folder.</param>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files.</returns>
    private static AppIconFiles Apple(AppIconArt art, string folder, string applicationId, CancellationToken cancellationToken)
    {
        DesktopEntry.RequireApplicationId(applicationId);
        var install = Path.Combine(folder, InstallName);
        _ = Directory.CreateDirectory(install);
        var icon = Path.Combine(install, $"{applicationId}.icns");
        WriteChanged(icon, IcnsFile.Write(art, cancellationToken));
        return new(string.Empty, icon, AppIconResources.IconFile, install);
    }

    /// <summary>Writes the hicolor theme's icons and the desktop entry, laid out as they are installed.</summary>
    /// <param name="art">The art.</param>
    /// <param name="folder">The end point's folder.</param>
    /// <param name="request">What to bake.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files.</returns>
    private static AppIconFiles Linux(AppIconArt art, string folder, AppIconRequest request, CancellationToken cancellationToken)
    {
        var install = Path.Combine(folder, InstallName);
        IconThemeFile[] entries = request.WritesEntry
            ? [new($"share/applications/{request.ApplicationId}.desktop", Encoding.UTF8.GetBytes(DesktopEntry.Write(request.ApplicationId, request.ApplicationName, request.Program)))]
            : [];
        IconThemeFile[] files = [.. HicolorIcons.Files(art, request.ApplicationId, cancellationToken), .. entries];
        foreach (var file in files)
        {
            var path = Path.Combine(install, file.Path);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteChanged(path, file.Bytes);
        }

        var pixels = Path.Combine(folder, WindowIconName);
        WriteChanged(pixels, WindowIconFile.Write(art, cancellationToken));
        return new(string.Empty, pixels, AppIconResources.WindowIcon, install);
    }
}
