// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>The user's folders that the system's font folders are found from.</summary>
/// <param name="Home">The user's home folder.</param>
/// <param name="SystemFonts">The folder Windows keeps its fonts in.</param>
/// <param name="LocalData">The user's local application data folder, which holds fonts installed for one user on Windows.</param>
[DebuggerDisplay("FontPlaces: {Home}")]
internal readonly record struct FontPlaces(string Home, string SystemFonts, string LocalData);
