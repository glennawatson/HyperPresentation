// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Finds files of the repository the tests were built in.</summary>
internal static class Repository
{
    /// <summary>Finds a file above the test binaries.</summary>
    /// <param name="relative">The file's path from the repository's root.</param>
    /// <returns>The file's full path.</returns>
    /// <exception cref="FileNotFoundException">No folder above the binaries has the file.</exception>
    internal static string Find(string relative)
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
        {
            var candidate = Path.Combine(at.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"{relative} is not above the test binaries.");
    }
}
