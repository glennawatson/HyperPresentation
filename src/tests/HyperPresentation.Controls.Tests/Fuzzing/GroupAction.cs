// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>What one step of a window group case does.</summary>
internal enum GroupAction
{
    /// <summary>Opens a view in a new window.</summary>
    Open = 0,

    /// <summary>The user closes an open window.</summary>
    UserCloses = 1,

    /// <summary>The subscriber that opened a window lets go, which closes it.</summary>
    Unsubscribe = 2,

    /// <summary>Work is posted to the windows' thread.</summary>
    Post = 3,

    /// <summary>The loop reads every window once.</summary>
    Pump = 4,
}
