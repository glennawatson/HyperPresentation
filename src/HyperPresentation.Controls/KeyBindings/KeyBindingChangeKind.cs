// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The kinds of change a <see cref="KeyBindingRegistry"/> reports.</summary>
public enum KeyBindingChangeKind
{
    /// <summary>One action's chords were changed.</summary>
    Changed = 0,

    /// <summary>One action went back to its standard chords.</summary>
    Reset = 1,

    /// <summary>Every action went back to its standard chords.</summary>
    ResetAll = 2,

    /// <summary>One or more actions were defined or their descriptions were changed.</summary>
    Defined = 3,

    /// <summary>A file's defaults or overrides were loaded.</summary>
    Loaded = 4,

    /// <summary>The last change was undone.</summary>
    Undone = 5,
}
