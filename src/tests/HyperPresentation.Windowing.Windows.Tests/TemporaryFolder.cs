// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A folder in the temporary area that a test fills with files and that is deleted with it.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    /// <summary>The folder.</summary>
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("hyperpresentation-tests-");

    /// <summary>Gets the full path of the folder.</summary>
    internal string Path => _directory.FullName;

    /// <inheritdoc/>
    public void Dispose() => _directory.Delete(true);

    /// <summary>Makes an empty file.</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The file's full path.</returns>
    internal string Create(string name)
    {
        var path = System.IO.Path.Combine(Path, name);
        File.WriteAllBytes(path, []);
        return path;
    }

    /// <summary>Makes a folder inside this one.</summary>
    /// <param name="name">The folder's name.</param>
    /// <returns>The folder's full path.</returns>
    internal string CreateFolder(string name) => _directory.CreateSubdirectory(name).FullName;
}
