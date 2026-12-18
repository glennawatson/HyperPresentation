// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>What the generator makes of one layout: the source of its screen's registration, the icons it needs, and what is wrong.</summary>
/// <param name="HintName">The name of the source file to add, or empty when there is none.</param>
/// <param name="Source">The registration's C# source, or empty when something is wrong.</param>
/// <param name="Needs">The icons the screen needs.</param>
/// <param name="Problems">What is wrong.</param>
[DebuggerDisplay("ScreenPlan: {HintName} {Problems.Length} problems")]
public sealed record ScreenPlan(string HintName, string Source, EquatableArray<Needed> Needs, EquatableArray<DiagnosticInfo> Problems);
