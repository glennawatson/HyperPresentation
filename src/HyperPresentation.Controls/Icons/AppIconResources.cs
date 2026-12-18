// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Controls.Icons;

/// <summary>The resources the build puts in an app's assembly for the icon it shows while it runs.</summary>
public static class AppIconResources
{
    /// <summary>The name of the macOS icon file.</summary>
    public static readonly string IconFile = "HyperPresentation.AppIcon.icns";

    /// <summary>The name of the pixels a window on Linux shows as its icon.</summary>
    public static readonly string WindowIcon = "HyperPresentation.AppIcon.argb";

    /// <summary>Reads a resource of an assembly.</summary>
    /// <param name="assembly">The assembly, or <see langword="null"/> when the program has no managed entry point.</param>
    /// <param name="name">The resource's name.</param>
    /// <returns>The resource's bytes, or empty when the assembly has none of the name.</returns>
    public static byte[] Read(Assembly? assembly, string name)
    {
        using var stream = assembly?.GetManifestResourceStream(name);
        if (stream is null)
        {
            return [];
        }

        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
