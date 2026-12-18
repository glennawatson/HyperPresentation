// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>A pattern compiled ahead, with every state of its table, as the source generator writes it.</summary>
/// <param name="Steps">The instructions.</param>
/// <param name="Sets">The sets they name.</param>
/// <param name="Kinds">One more than the kind of each of the first 256 characters.</param>
/// <param name="Masks">For each kind, a bit for each instruction that takes it.</param>
/// <param name="Next">For each state and kind, 1 for no match to follow, or 2 more than the place of the next state's row.</param>
/// <param name="Accepts">For each state, whether a match ends there when the text does.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
[DebuggerDisplay("PrebuiltPattern: {Accepts.Length} states")]
public sealed record PrebuiltPattern(PatternStep[] Steps, PatternSet[] Sets, byte[] Kinds, ulong[] Masks, int[] Next, bool[] Accepts);
