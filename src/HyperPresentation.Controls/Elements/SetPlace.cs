// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>An option's place in its set, counted from 1, and the set's size.</summary>
/// <param name="Position">The place, or 0 when the element is in no set.</param>
/// <param name="Size">The size, or 0.</param>
[DebuggerDisplay("SetPlace: {Position} of {Size}")]
internal readonly record struct SetPlace(int Position, int Size);
