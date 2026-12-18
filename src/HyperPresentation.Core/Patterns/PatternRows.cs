// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>The arrays a table is read from. They are replaced, never resized, when a table grows.</summary>
/// <param name="Next">For each state and kind, 0 while unknown, 1 for no match to follow, or 2 more than the next state's row.</param>
/// <param name="Accepts">For each state, whether a match ends there when the text does.</param>
/// <param name="Scans">For each state, the scan that skips the ASCII characters keeping it, once made.</param>
[DebuggerDisplay("PatternRows: {Accepts.Length} states of room")]
internal sealed record PatternRows(int[] Next, bool[] Accepts, PatternScan?[] Scans);
