// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.InteropServices;

namespace HyperPresentation.Core.Platform;

/// <summary>
/// Finds optional native libraries, such as libX11 or the Vulkan loader, by their file names on each operating system. .NET
/// allows one import resolver per assembly, so an assembly registers every library it imports in one table; libraries not in
/// the table use the default probing. Nothing is kept here: the resolver holds the table it was given.
/// </summary>
public static class NativeLibraries
{
    /// <summary>
    /// Installs the import resolver of an assembly, which finds each library in the table by the file names listed for it. The
    /// first call for an assembly installs it; later calls, and an assembly that installed a resolver of its own, change nothing.
    /// </summary>
    /// <param name="assembly">The importing assembly.</param>
    /// <param name="libraries">The file names to try for each library name used in the assembly's imports, most specific first; bare names use the system search path.</param>
    /// <returns><see langword="true"/> when this call installed the resolver.</returns>
    public static bool Register(Assembly assembly, IReadOnlyDictionary<string, string[]> libraries)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(libraries);
        try
        {
            NativeLibrary.SetDllImportResolver(assembly, (library, _, _) => Resolve(libraries, library));
            return true;
        }
        catch (InvalidOperationException)
        {
            // The assembly already has a resolver: an earlier call installed this table, or the assembly installed its own.
            return false;
        }
    }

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

    /// <summary>Resolves one import through a table, as the installed resolver does.</summary>
    /// <param name="libraries">The table.</param>
    /// <param name="library">The library name the import uses.</param>
    /// <returns>The library's handle, or 0 so the runtime's default probing runs.</returns>
    internal static nint Resolve(IReadOnlyDictionary<string, string[]> libraries, string library) =>
        libraries.TryGetValue(library, out var candidates) && TryLoad(candidates, out var handle) ? handle : 0;
}
