// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Generator;

/// <summary>The icons a screen needs as one end point's bake made them.</summary>
/// <param name="Target">The end point.</param>
/// <param name="Needs">The icons.</param>
[DebuggerDisplay("BakedFormat: {Target} {Needs.Count} icons")]
public sealed record BakedFormat(BakeTarget Target, IReadOnlyList<Needed> Needs);
