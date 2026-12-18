// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>What the rules say about whether a key chooses its menu item whichever control has the keyboard.</summary>
internal enum ShortcutOutcome
{
    /// <summary>The item is always chosen.</summary>
    Always = 0,

    /// <summary>The item is never chosen.</summary>
    Never = 1,

    /// <summary>It depends on the control that has the keyboard.</summary>
    Depends = 2,
}
