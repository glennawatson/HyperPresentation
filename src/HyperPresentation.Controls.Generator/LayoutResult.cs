// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>What reading one layout gives the generator.</summary>
/// <param name="Spec">The class to write, or <see langword="null"/> for a layout with an error.</param>
/// <param name="Problems">The problems the generator reports itself, which is empty unless the analyzer's would be hidden.</param>
[DebuggerDisplay("LayoutResult: {Problems.Length} problems")]
internal sealed record LayoutResult(ViewSpec? Spec, ImmutableArray<Diagnostic> Problems);
