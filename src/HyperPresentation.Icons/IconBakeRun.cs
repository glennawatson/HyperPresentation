// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons;

/// <summary>
/// The work of the build's bake: for each layout, bakes every icon it declares for one end point and writes the manifest the end point's
/// generator reads. It writes a manifest only when its text changed, so a build whose icons did not change leaves them as they were and
/// the compiler is not run again for them.
/// </summary>
public static class IconBakeRun
{
    /// <summary>The number of hexadecimal digits of a layout's path that make its manifest's name different from another layout's of the same file name.</summary>
    private const int PathDigits = 8;

    /// <summary>The ending of the name of the file a baked icon is written to.</summary>
    private const string BlobExtension = ".hpic";

    /// <summary>Bakes the icons of layouts.</summary>
    /// <param name="layouts">The layout files' paths.</param>
    /// <param name="endPoint">The end point's name.</param>
    /// <param name="outputDirectory">The folder the manifests are written in.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The manifests' paths, one for each layout that declares an icon.</returns>
    /// <exception cref="ArgumentException">The end point is not one of <see cref="EndPoints"/>.</exception>
    public static string[] Run(IReadOnlyList<string> layouts, string endPoint, string outputDirectory, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layouts);
        ArgumentException.ThrowIfNullOrEmpty(outputDirectory);
        var target = EndPoints.TargetOf(endPoint);
        if (target == BakeTarget.None)
        {
            var names = $"{EndPoints.Linux}, {EndPoints.Windows}, {EndPoints.Apple} or {EndPoints.Browser}";
            throw new ArgumentException($"\"{endPoint}\" is not an end point: use {names}.", nameof(endPoint));
        }

        _ = Directory.CreateDirectory(outputDirectory);
        var written = new List<string>();
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var layout in layouts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (BakeLayout(Path.GetFullPath(layout), target, outputDirectory, kept, cancellationToken) is { } manifest)
            {
                written.Add(manifest);
            }
        }

        // An icon that no layout declares any more must not stay in the assembly.
        foreach (var stale in Directory.GetFiles(outputDirectory, $"*{BlobExtension}"))
        {
            if (!kept.Contains(stale))
            {
                File.Delete(stale);
            }
        }

        return [.. written];
    }

    /// <summary>Gets the path of the file a baked icon is written to, which the build embeds as the icon's resource.</summary>
    /// <param name="id">The icon's identity as the manifest writes it, sixteen hexadecimal digits.</param>
    /// <param name="outputDirectory">The folder the bake writes in.</param>
    /// <returns>The path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string BlobPath(string id, string outputDirectory) => Path.Combine(outputDirectory, id + BlobExtension);

    /// <summary>Gets the path of the manifest of a layout.</summary>
    /// <param name="layout">The layout's full path.</param>
    /// <param name="outputDirectory">The folder the manifests are written in.</param>
    /// <returns>The path, made of the layout's file name and a few digits of the hash of its path.</returns>
    public static string ManifestPath(string layout, string outputDirectory)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(layout))).Substring(0, PathDigits);
        return Path.Combine(outputDirectory, $"{Path.GetFileName(layout)}.{hash}{BakeManifest.Extension}");
    }

    /// <summary>Bakes the icons of one layout.</summary>
    /// <param name="layout">The layout's full path.</param>
    /// <param name="target">The end point.</param>
    /// <param name="outputDirectory">The folder the manifest and the baked icons are written in.</param>
    /// <param name="kept">Receives the path of each baked icon the layout needs.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The manifest's path, or <see langword="null"/> when the layout cannot be read or declares no icon.</returns>
    private static string? BakeLayout(string layout, BakeTarget target, string outputDirectory, HashSet<string> kept, CancellationToken cancellationToken)
    {
        var manifestPath = ManifestPath(layout, outputDirectory);
        if (ReadText(layout) is not { } text || LayoutIconReader.Read(layout, text) is not { Declared.Length: > 0 } icons)
        {
            // A manifest left from when the layout declared icons would feed the generator what is no longer wanted.
            File.Delete(manifestPath);
            return null;
        }

        var entries = new List<ManifestEntry>();
        foreach (var declared in icons.Declared)
        {
            var entry = BakeOne(Path.GetDirectoryName(layout.AsSpan()).ToString(), declared, target, cancellationToken);
            entries.Add(entry);
            if (entry.Status == BakeStatus.Baked)
            {
                _ = kept.Add(WriteBlob(entry.Text, target, outputDirectory));
            }
        }

        var manifest = new BakeManifest(layout, EndPoints.NameOf(target), new([.. entries])).Write();
        if (!File.Exists(manifestPath) || File.ReadAllText(manifestPath) != manifest)
        {
            File.WriteAllText(manifestPath, manifest);
        }

        return manifestPath;
    }

    /// <summary>Bakes one declared icon from its file.</summary>
    /// <param name="folder">The layout's folder, which the file is relative to.</param>
    /// <param name="declaration">The declaration.</param>
    /// <param name="target">The end point.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The manifest entry.</returns>
    private static ManifestEntry BakeOne(string folder, IconDeclaration declaration, BakeTarget target, CancellationToken cancellationToken)
    {
        // What the declaration changes for this end point is baked, so each end point can have an icon of its own.
        var declared = declaration.For(EndPoints.NameOf(target));
        if (declared.File.Length == 0)
        {
            return new(declared.Name, declared.File, BakeStatus.Missing, "the declaration has no file");
        }

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(SourcePath(folder, declared.File, EndPoints.NameOf(target)));
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(declared.Name, declared.File, BakeStatus.Missing, $"the file cannot be read: {problem.Message}");
        }

        var result = IconBaker.Bake(bytes, declared, target, cancellationToken);
        return new(declared.Name, declared.File, result.Status, result.Status == BakeStatus.Baked ? Convert.ToBase64String(result.Bytes) : result.Message);
    }

    /// <summary>
    /// Finds the file to bake an icon from for an end point. An end point can have its own version of a file by folder: for
    /// <c>icons/mark.svg</c>, a file <c>icons/Windows/mark.svg</c> (or <c>icons/windows/mark.svg</c>) is the one the Windows end point bakes.
    /// </summary>
    /// <param name="folder">The layout's folder, which the file is relative to.</param>
    /// <param name="file">The declared file, relative to the layout.</param>
    /// <param name="endPoint">The end point's name.</param>
    /// <returns>The end point's own file when there is one, otherwise the declared file.</returns>
    private static string SourcePath(string folder, string file, string endPoint)
    {
        var declared = Path.Combine(folder, file);
        var directory = Path.GetDirectoryName(declared.AsSpan()).ToString();
        var name = Path.GetFileName(declared);
        foreach (var candidate in new[] { endPoint, endPoint.ToLowerInvariant() })
        {
            var own = Path.Combine(directory, candidate, name);
            if (File.Exists(own))
            {
                return own;
            }
        }

        return declared;
    }

    /// <summary>Writes a baked icon to its file, named by its identity, unless the file is already there.</summary>
    /// <param name="base64">The baked bytes as the manifest holds them, which the bake made and so the loader accepts.</param>
    /// <param name="target">The end point.</param>
    /// <param name="outputDirectory">The folder to write in.</param>
    /// <returns>The file's path.</returns>
    private static string WriteBlob(string base64, BakeTarget target, string outputDirectory)
    {
        var bytes = Convert.FromBase64String(base64);
        _ = BakedLayout.Check(bytes, target, out var header);
        var path = BlobPath(header.Id.ToString("x16"), outputDirectory);

        // The name is the identity of the bytes, so a file of the name already holds them.
        if (!File.Exists(path))
        {
            File.WriteAllBytes(path, bytes);
        }

        return path;
    }

    /// <summary>Reads a layout's text.</summary>
    /// <param name="layout">The layout's path.</param>
    /// <returns>The text, or <see langword="null"/> when the file cannot be read.</returns>
    private static string? ReadText(string layout)
    {
        try
        {
            return File.ReadAllText(layout);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
