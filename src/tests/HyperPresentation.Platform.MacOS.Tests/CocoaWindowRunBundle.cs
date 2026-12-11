// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Finds the window run app's bundle, which the build records in this assembly.</summary>
internal static class CocoaWindowRunBundle
{
    /// <summary>
    /// The environment variable that names the folder of the window run app's assemblies. The coverage settings in testconfig.json list
    /// it as a folder to instrument, so the libraries the window run app loads record coverage too.
    /// </summary>
    internal const string AssembliesVariable = "HYPERPRESENTATION_COCOAWINDOWRUN_ASSEMBLIES";

    /// <summary>The key of the assembly metadata that holds the path of the window run app's program.</summary>
    private const string ProgramMetadataKey = "CocoaWindowRun";

    /// <summary>Gets the path of the window run app's program, inside its app bundle.</summary>
    /// <returns>The path.</returns>
    /// <exception cref="InvalidOperationException">The build recorded no path.</exception>
    internal static string ProgramPath() =>
        typeof(CocoaWindowRunBundle).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(static attribute => attribute.Key == ProgramMetadataKey)?.Value
        ?? throw new InvalidOperationException("The build recorded no path for the window run app.");

    /// <summary>Gets the folder that holds the window run app's assemblies, beside its program's folder in the bundle.</summary>
    /// <returns>The full path of the folder.</returns>
    internal static string AssemblyDirectory() => AssemblyDirectory(ProgramPath());

    /// <summary>Gets the folder that holds an app bundle's assemblies from the path of its program.</summary>
    /// <param name="programPath">The program's path, in the bundle's <c>Contents/MacOS</c> folder.</param>
    /// <returns>The full path of the bundle's <c>Contents/MonoBundle</c> folder.</returns>
    internal static string AssemblyDirectory(string programPath) =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(programPath) ?? string.Empty, "..", "MonoBundle"));
}
