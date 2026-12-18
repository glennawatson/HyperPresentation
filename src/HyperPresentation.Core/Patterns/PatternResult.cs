// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>The outcome of one match, and why a value was not checked.</summary>
/// <param name="Outcome">The outcome.</param>
/// <param name="Reason">Why the value was not checked; empty for a value that was.</param>
[DebuggerDisplay("PatternResult: {Outcome} {Reason}")]
public readonly record struct PatternResult(PatternOutcome Outcome, string Reason)
{
    /// <summary>Gets the result of a value that matches.</summary>
    public static PatternResult Matched => new(PatternOutcome.Matched, string.Empty);

    /// <summary>Gets the result of a value that does not match.</summary>
    public static PatternResult NotMatched => new(PatternOutcome.NotMatched, string.Empty);
}
