// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>A class of characters in a set, such as <c>\d</c> or <c>\p{Lu}</c>.</summary>
/// <param name="Mask">A bit for each Unicode general category in the class; 0 for white space.</param>
/// <param name="Negated">Whether the class is of every other character.</param>
[DebuggerDisplay("PatternCategory: {Mask} {Negated}")]
public readonly record struct PatternCategory(int Mask, bool Negated);
