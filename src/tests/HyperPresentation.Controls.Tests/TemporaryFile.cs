// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>A file path inside its own temporary directory, deleted with the directory on dispose.</summary>
/// <param name="Directory">The temporary directory.</param>
/// <param name="Path">The file path inside the directory.</param>
internal sealed record TemporaryFile(DirectoryInfo Directory, string Path) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose() => Directory.Delete(true);

    /// <summary>Creates a new temporary directory and names a file in it.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>The temporary file path, which does not exist yet.</returns>
    internal static TemporaryFile Create(string name)
    {
        var directory = System.IO.Directory.CreateTempSubdirectory("hyperpresentation-media-");
        return new(directory, System.IO.Path.Combine(directory.FullName, name));
    }
}
