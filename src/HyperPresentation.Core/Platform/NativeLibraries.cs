// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Core.Platform;

/// <summary>
/// Loads optional native libraries, such as the Vulkan loader, whose file names differ on each operating system. The caller
/// keeps the handle and finds each function in it with <see cref="NativeLibrary.TryGetExport"/>.
/// </summary>
public static class NativeLibraries
{
    /// <summary>Loads a library from the first of its file names that loads.</summary>
    /// <param name="candidates">The file names to try, most specific first; a bare name is looked for beside the application, then on the system search path.</param>
    /// <param name="handle">The library's handle, or 0 when none loaded.</param>
    /// <returns><see langword="true"/> when one loaded.</returns>
    public static bool TryLoad(IReadOnlyList<string> candidates, out nint handle)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        foreach (var candidate in candidates)
        {
            // The system loader takes an empty name as the program itself and cuts a name at a null character, so such a name
            // would load something other than the library it names.
            if (string.IsNullOrEmpty(candidate) || candidate.Contains('\0', StringComparison.Ordinal))
            {
                continue;
            }

            if (!Path.IsPathRooted(candidate) && NativeLibrary.TryLoad(Path.Combine(AppContext.BaseDirectory, candidate), out handle))
            {
                return true;
            }

            if (NativeLibrary.TryLoad(candidate, out handle))
            {
                return true;
            }
        }

        handle = 0;
        return false;
    }
}
