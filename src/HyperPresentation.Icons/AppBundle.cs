// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>
/// Writes a macOS app bundle: <c>Contents/Info.plist</c>, the program in <c>Contents/MacOS</c> and its icon in <c>Contents/Resources</c>,
/// as Apple's bundle structure has it
/// (<see href="https://developer.apple.com/library/archive/documentation/CoreFoundation/Conceptual/CFBundles/BundleTypes/BundleTypes.html"/>).
/// A dynamic library goes in <c>Contents/Frameworks</c>, where Apple has code of that kind
/// (<see href="https://developer.apple.com/documentation/bundleresources/placing-content-in-a-bundle"/>), with a link to it in the program's
/// folder, where the .NET host looks for it. The managed assemblies and the host's own files stay in the program's folder: the host reads them
/// from there. The build does not sign the bundle; the release pipeline does.
/// Libraries for other systems are left out. <c>codesign</c> takes any folder in a code location with a dot in its name to be a bundle and
/// refuses it (<see href="https://developer.apple.com/documentation/bundleresources/placing-content-in-a-bundle"/>), so a folder that holds
/// one goes to <c>Contents/Resources</c>, with a link to it in <c>Contents/MacOS</c>, where the program looks for it.
/// </summary>
public static class AppBundle
{
    /// <summary>The ending of a bundle's folder.</summary>
    private const string Extension = ".app";

    /// <summary>The folder a publish writes inside the build's folder, which is not part of the built program.</summary>
    private const string PublishFolder = "publish";

    /// <summary>The folder of a build's libraries that differ by system, one folder for each runtime identifier.</summary>
    private const string RuntimesFolder = "runtimes";

    /// <summary>The bundle's folder for what is not code.</summary>
    private const string ResourcesFolder = "Resources";

    /// <summary>The bundle's folder for dynamic libraries.</summary>
    private const string FrameworksFolder = "Frameworks";

    /// <summary>The ending of a dynamic library's file.</summary>
    private const string LibraryExtension = ".dylib";

    /// <summary>Writes the bundle beside the built program, replacing the one an earlier build left.</summary>
    /// <param name="request">What to bundle.</param>
    /// <param name="cancellationToken">Cancels the copying.</param>
    /// <returns>The bundle's folder.</returns>
    /// <exception cref="ArgumentException">The name cannot name a folder, or the id cannot name an app.</exception>
    /// <exception cref="FileNotFoundException">The program, the icon or the property list is not there.</exception>
    public static string Write(AppBundleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.ApplicationName);
        ArgumentException.ThrowIfNullOrEmpty(request.Executable);
        if (request.ApplicationName.AsSpan().ContainsAny('/', '\\'))
        {
            throw new ArgumentException($"\"{request.ApplicationName}\" cannot name an app bundle: it holds a path separator.", nameof(request));
        }

        var plist = AppBundlePlist.Write(request);
        Require(Path.Combine(request.ProgramDirectory, request.Executable));
        if (request.IconFile.Length > 0)
        {
            Require(request.IconFile);
        }

        if (request.PropertyListFile.Length > 0)
        {
            Require(request.PropertyListFile);
            plist = AppBundlePlist.Merge(plist, File.ReadAllBytes(request.PropertyListFile));
        }

        var bundle = Path.Combine(request.ProgramDirectory, request.ApplicationName + Extension);
        if (Directory.Exists(bundle))
        {
            Directory.Delete(bundle, true);
        }

        var contents = Path.Combine(bundle, "Contents");
        var resources = Path.Combine(contents, ResourcesFolder);
        _ = Directory.CreateDirectory(resources);
        if (request.IconFile.Length > 0)
        {
            File.Copy(request.IconFile, Path.Combine(resources, Path.GetFileName(request.IconFile)));
        }

        CopyProgram(request.ProgramDirectory, contents, cancellationToken);
        File.WriteAllBytes(Path.Combine(contents, "Info.plist"), plist);
        return bundle;
    }

    /// <summary>Refuses a file that is not there.</summary>
    /// <param name="path">The file.</param>
    /// <exception cref="FileNotFoundException">It is not there.</exception>
    private static void Require(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"The app bundle needs \"{path}\".", path);
        }
    }

    /// <summary>Copies the built program's files. A file keeps its Unix permissions, so the program stays one that can be started.</summary>
    /// <param name="source">The built program's folder.</param>
    /// <param name="contents">The bundle's <c>Contents</c> folder.</param>
    /// <param name="cancellationToken">Cancels the copying.</param>
    private static void CopyProgram(string source, string contents, CancellationToken cancellationToken)
    {
        var files = Array.ConvertAll(Directory.GetFiles(source, "*", SearchOption.AllDirectories), file => Path.GetRelativePath(source, file));
        var dotted = FoldersHoldingADot(files);
        var code = Path.Combine(contents, "MacOS");
        var resources = Path.Combine(contents, ResourcesFolder);
        foreach (var relative in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsBundledElsewhere(relative) || IsForAnotherSystem(relative))
            {
                continue;
            }

            var copy = Path.Combine(dotted.Contains(TopFolder(relative)) ? resources : code, relative);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            if (IsLibraryForFrameworks(relative))
            {
                // A link from where the host looks for the library to the library, which is where Apple has it.
                var home = Path.Combine(contents, FrameworksFolder, relative);
                _ = Directory.CreateDirectory(Path.GetDirectoryName(home)!);
                File.Copy(Path.Combine(source, relative), home);
                _ = File.CreateSymbolicLink(copy, Path.GetRelativePath(Path.GetDirectoryName(copy)!, home));
                continue;
            }

            File.Copy(Path.Combine(source, relative), copy);
        }

        foreach (var folder in dotted)
        {
            _ = Directory.CreateSymbolicLink(Path.Combine(code, folder), Path.Combine("..", ResourcesFolder, folder));
        }
    }

    /// <summary>Finds the top folders of the program that are, or hold, a folder with a dot in its name.</summary>
    /// <param name="files">The files, from the build's folder.</param>
    /// <returns>The folders' names.</returns>
    private static HashSet<string> FoldersHoldingADot(string[] files)
    {
        var folders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relative in files)
        {
            if (!IsBundledElsewhere(relative) && !IsForAnotherSystem(relative) && Path.GetDirectoryName(relative.AsSpan()).Contains('.'))
            {
                _ = folders.Add(TopFolder(relative));
            }
        }

        return folders;
    }

    /// <summary>
    /// Tells whether a file is a dynamic library that can go in the frameworks folder: one whose folders have no dot in their names, as
    /// <c>codesign</c> takes a folder with a dot to be a bundle there as it does in the program's folder.
    /// </summary>
    /// <param name="relative">The file, from the build's folder.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool IsLibraryForFrameworks(string relative) =>
        relative.EndsWith(LibraryExtension, StringComparison.Ordinal) && !Path.GetDirectoryName(relative.AsSpan()).Contains('.');

    /// <summary>Gets the first folder of a file's path.</summary>
    /// <param name="relative">The file, from the build's folder.</param>
    /// <returns>The folder, or empty for a file in the build's folder itself.</returns>
    private static string TopFolder(string relative)
    {
        var separator = relative.IndexOf(Path.DirectorySeparatorChar, StringComparison.Ordinal);
        return separator < 0 ? string.Empty : relative[..separator];
    }

    /// <summary>Tells whether a file is a library for a system a Mac never takes one from.</summary>
    /// <param name="relative">The file, from the build's folder.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsForAnotherSystem(string relative)
    {
        if (!string.Equals(TopFolder(relative), RuntimesFolder, StringComparison.Ordinal))
        {
            return false;
        }

        // A file in the runtimes folder itself names no system.
        var rest = relative.AsSpan(RuntimesFolder.Length + 1);
        var separator = rest.IndexOf(Path.DirectorySeparatorChar);
        if (separator < 0)
        {
            return false;
        }

        var system = rest[..separator];
        return !system.StartsWith("osx", StringComparison.Ordinal)
            && !system.StartsWith("unix", StringComparison.Ordinal)
            && !system.SequenceEqual("any");
    }

    /// <summary>Tells whether a file of the build's folder belongs to a bundle or a publish rather than to the program.</summary>
    /// <param name="relative">The file, from the build's folder.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsBundledElsewhere(string relative)
    {
        var separator = relative.IndexOf(Path.DirectorySeparatorChar, StringComparison.Ordinal);
        if (separator < 0)
        {
            return false;
        }

        var folder = relative.AsSpan(0, separator);
        return folder.EndsWith(Extension, StringComparison.Ordinal) || folder.SequenceEqual(PublishFolder);
    }
}
