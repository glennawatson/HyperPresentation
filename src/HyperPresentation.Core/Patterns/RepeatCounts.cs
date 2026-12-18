// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>The counts of a repetition in braces.</summary>
/// <param name="Least">The fewest times.</param>
/// <param name="Most">The most times, or -1 for no most.</param>
internal readonly record struct RepeatCounts(int Least, int Most);
