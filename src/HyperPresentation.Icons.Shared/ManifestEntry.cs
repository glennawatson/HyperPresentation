// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What the bake of one declared icon produced.</summary>
/// <param name="Name">The icon's name.</param>
/// <param name="File">The source file as the layout wrote it.</param>
/// <param name="Status">How the bake went.</param>
/// <param name="Text">The baked bytes in Base64 for a baked icon, and what went wrong for any other.</param>
[DebuggerDisplay("ManifestEntry: {Name} {Status}")]
public sealed record ManifestEntry(string Name, string File, BakeStatus Status, string Text);
