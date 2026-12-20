// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>A layout with the manifests baked for it, one for each end point.</summary>
/// <param name="Layout">The layout.</param>
/// <param name="Manifests">Its manifests.</param>
[DebuggerDisplay("LayoutManifests: {Layout.Icons.Screen}, {Manifests.Length} manifests")]
public sealed record LayoutManifests(LayoutScan Layout, EquatableArray<BakeManifest> Manifests);
