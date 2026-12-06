// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>A layout file as the compiler gave it: compared by path and text, so an unchanged file regenerates nothing.</summary>
/// <param name="Path">The file's path.</param>
/// <param name="Text">The file's text.</param>
[DebuggerDisplay("LayoutFile: {Path}")]
internal sealed record LayoutFile(string Path, string Text);
