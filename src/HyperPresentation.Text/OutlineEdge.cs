// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>A directed line segment in a closed outline, in surface pixels with y increasing downwards.</summary>
/// <param name="FromX">The start column.</param>
/// <param name="FromY">The start row.</param>
/// <param name="ToX">The end column.</param>
/// <param name="ToY">The end row.</param>
[DebuggerDisplay("OutlineEdge ({FromX}, {FromY}) to ({ToX}, {ToY})")]
public readonly record struct OutlineEdge(float FromX, float FromY, float ToX, float ToY);
