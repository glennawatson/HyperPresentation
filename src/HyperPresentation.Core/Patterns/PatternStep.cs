// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>One instruction of a compiled pattern. Its targets are counted from its own place, so a run of them can be copied.</summary>
/// <param name="Op">What it does.</param>
/// <param name="Value">The character, the set's place or the anchor.</param>
/// <param name="First">The preferred way of a split, or where a jump goes.</param>
/// <param name="Second">The other way of a split.</param>
[DebuggerDisplay("PatternStep: {Op} {Value} {First} {Second}")]
public readonly record struct PatternStep(PatternOp Op, int Value, int First, int Second);
