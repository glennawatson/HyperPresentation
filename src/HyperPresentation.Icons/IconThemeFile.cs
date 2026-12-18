// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>One file an app installs for its desktop.</summary>
/// <param name="Path">Where it goes, relative to the folder installed into, with forward slashes.</param>
/// <param name="Bytes">Its bytes.</param>
[DebuggerDisplay("IconThemeFile {Path}")]
public sealed record IconThemeFile(string Path, byte[] Bytes);
