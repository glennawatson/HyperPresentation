// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Animation;

/// <summary>How an animated value gathers and loses speed on its way.</summary>
public enum Easing
{
    /// <summary>Starts fast and slows to a stop, which suits something arriving.</summary>
    Out = 0,

    /// <summary>Starts slowly and speeds up, which suits something leaving.</summary>
    In = 1,

    /// <summary>Starts and stops slowly, which suits something moving from place to place.</summary>
    InOut = 2,

    /// <summary>Keeps one speed, which suits progress.</summary>
    Linear = 3,
}
