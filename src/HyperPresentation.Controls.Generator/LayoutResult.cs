// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>What reading a layout gave: the plan to write, unless an error stops it, and every problem found.</summary>
/// <param name="Plan">The plan, or <see langword="null"/> when an error was found.</param>
/// <param name="Problems">The problems.</param>
[DebuggerDisplay("LayoutResult: {Problems.Count} problems")]
internal sealed record LayoutResult(ViewPlan? Plan, IReadOnlyList<Diagnostic> Problems);
