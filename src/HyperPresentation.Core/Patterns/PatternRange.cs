// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>A run of characters in a set.</summary>
/// <param name="First">The first.</param>
/// <param name="Last">The last.</param>
[DebuggerDisplay("PatternRange: {First} to {Last}")]
public readonly record struct PatternRange(char First, char Last);
