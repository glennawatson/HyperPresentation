// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>A layout's icons with where each is written.</summary>
/// <param name="Icons">What the layout says about icons.</param>
/// <param name="DeclaredAt">Where each declaration is, in the order of <see cref="LayoutIcons.Declared"/>.</param>
/// <param name="UsedAt">Where each use is, in the order of <see cref="LayoutIcons.Used"/>.</param>
[DebuggerDisplay("LayoutScan: {Icons.Screen}")]
public sealed record LayoutScan(LayoutIcons Icons, EquatableArray<Place> DeclaredAt, EquatableArray<Place> UsedAt);
