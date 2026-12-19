// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>Writes an app description file when it changed.</summary>
internal static class AppDescriptionFiles
{
    /// <summary>Writes a file in a folder made for it.</summary>
    /// <param name="path">The file.</param>
    /// <param name="bytes">The bytes.</param>
    internal static void Save(string path, byte[] bytes)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        AppIconBake.WriteChanged(path, bytes);
    }
}
