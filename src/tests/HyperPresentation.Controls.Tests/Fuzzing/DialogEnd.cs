// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>How a fuzz test ends a shown dialog.</summary>
public enum DialogEnd
{
    /// <summary>Accepts it.</summary>
    Accept = 0,

    /// <summary>Closes it.</summary>
    Close = 1,

    /// <summary>Drops the subscription that showed it.</summary>
    Drop = 2,

    /// <summary>Sets its result to yes.</summary>
    AnswerYes = 3,

    /// <summary>Sets its result to no.</summary>
    AnswerNo = 4,

    /// <summary>Sets its result to none, which leaves it open, then drops the subscription that showed it.</summary>
    AnswerNothing = 5,
}
