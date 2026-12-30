// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>The files the bake of an app's icon wrote.</summary>
/// <param name="ApplicationIcon">The <c>.ico</c> the compiler puts in a Windows executable, or empty.</param>
/// <param name="Resource">The file to embed in the assembly, or empty.</param>
/// <param name="ResourceName">The name the embedded file is read by, or empty.</param>
/// <param name="InstallDirectory">The folder whose files go beside the built program, with their folders, or empty.</param>
[DebuggerDisplay("AppIconFiles {ApplicationIcon} {ResourceName} {InstallDirectory}")]
public sealed record AppIconFiles(string ApplicationIcon, string Resource, string ResourceName, string InstallDirectory)
{
    /// <summary>Gets the folder whose files go in a page's web root, with their folders, or empty.</summary>
    public string WebDirectory { get; init; } = string.Empty;
}
