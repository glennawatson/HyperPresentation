// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>A set of characters a pattern takes one of.</summary>
/// <param name="Negated">Whether it takes every other character.</param>
/// <param name="Ranges">The runs of characters in it.</param>
/// <param name="Categories">The classes in it.</param>
[DebuggerDisplay("PatternSet: {Ranges.Length} runs, {Categories.Length} classes")]
public sealed record PatternSet(bool Negated, PatternRange[] Ranges, PatternCategory[] Categories);
