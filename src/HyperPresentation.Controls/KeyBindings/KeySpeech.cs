// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Conventions;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Says the names of keys aloud.</summary>
internal static class KeySpeech
{
    /// <summary>Names a key the way a screen reader says it clearly.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name.</returns>
    internal static string SpokenName(Key key) => key switch
    {
        Key.Plus => "Plus sign",
        Key.Minus => "Minus sign",
        Key.Comma => "Comma",
        Key.Period => "Period",
        Key.Escape => "Escape",
        Key.Delete => "Delete",
        _ => ShortcutLabels.NameOf(key),
    };
}
