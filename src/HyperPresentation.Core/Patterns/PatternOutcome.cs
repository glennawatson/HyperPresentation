// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>What matching a value against a pattern came to.</summary>
public enum PatternOutcome
{
    /// <summary>The value was not checked: the pattern is not supported or a limit was reached.</summary>
    NotChecked = 0,

    /// <summary>The whole value matches.</summary>
    Matched = 1,

    /// <summary>The value does not match.</summary>
    NotMatched = 2,
}
