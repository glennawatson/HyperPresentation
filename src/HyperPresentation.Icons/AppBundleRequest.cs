// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What the build asks of a macOS app bundle.</summary>
/// <param name="ApplicationId">The app's id.</param>
/// <param name="ApplicationName">The name people see, which also names the bundle's folder.</param>
/// <param name="Executable">The file name of the program the bundle starts.</param>
/// <param name="Version">The app's version; its leading numbers are used.</param>
/// <param name="IconFile">The path of the <c>.icns</c> file, or empty for an app without an icon.</param>
/// <param name="ProgramDirectory">The folder that holds the built program, where the bundle is written.</param>
[DebuggerDisplay("AppBundleRequest {ApplicationName}: {ProgramDirectory}")]
public sealed record AppBundleRequest(string ApplicationId, string ApplicationName, string Executable, string Version, string IconFile, string ProgramDirectory)
{
    /// <summary>
    /// Gets or initializes the path of a property list whose entries are added to the bundle's <c>Info.plist</c>, replacing those of
    /// the same key; empty for none.
    /// </summary>
    public string PropertyListFile { get; init; } = string.Empty;
}
