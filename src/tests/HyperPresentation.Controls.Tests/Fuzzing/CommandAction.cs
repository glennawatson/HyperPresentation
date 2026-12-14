// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Something a fuzz test does to a command link.</summary>
public enum CommandAction
{
    /// <summary>Follows one of the commands.</summary>
    Follow = 0,

    /// <summary>Follows no command.</summary>
    FollowNone = 1,

    /// <summary>Chooses a parameter.</summary>
    Choose = 2,

    /// <summary>Runs the command.</summary>
    Run = 3,

    /// <summary>Turns whether one of the commands can run over.</summary>
    Toggle = 4,

    /// <summary>Turns whether running one of the commands fails over.</summary>
    Break = 5,
}
