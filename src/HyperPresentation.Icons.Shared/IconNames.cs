// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>The names icons go by, shared by the layout generator, the baking and the end point generators so they always agree.</summary>
public static class IconNames
{
    /// <summary>The name an icon declared inside one control gets, which starts with a character no written name can start with.</summary>
    /// <param name="screen">The screen's class with its namespace.</param>
    /// <param name="start">Where the declaration starts in the layout's text.</param>
    /// <returns>The name.</returns>
    public static string Inline(string screen, int start) => $"\u0001{screen}:{start}";

    /// <summary>Tells whether a name is one <see cref="Inline"/> made.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsInline(string name) => name.Length > 0 && name[0] == '\u0001';
}
