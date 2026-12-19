// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Text;

/// <summary>Lists the folders this system keeps fonts in.</summary>
internal static class SystemFontFolders
{
    /// <summary>Lists the folders the system keeps fonts in.</summary>
    /// <returns>The folders, which may not all exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string[] ListFolders() =>
        FallbackFonts.FontFolders(new(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)));
}
