// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One step of a run on a block list: a kind of step and two numbers it takes its details from.</summary>
/// <param name="Kind">The kind of step.</param>
/// <param name="First">The first number.</param>
/// <param name="Second">The second number.</param>
[DebuggerDisplay("BlockStep: {Kind} {First}, {Second}")]
internal readonly record struct BlockStep(int Kind, int First, int Second);
