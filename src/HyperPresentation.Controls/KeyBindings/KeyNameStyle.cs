// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>How a key is named when a chord is written.</summary>
public enum KeyNameStyle
{
    /// <summary>The name stored in a file, which is the key's own name.</summary>
    Stored = 0,

    /// <summary>The name shown on screen, such as Page Up.</summary>
    Written = 1,

    /// <summary>The name a screen reader says, with punctuation spelled out.</summary>
    Spoken = 2,
}
