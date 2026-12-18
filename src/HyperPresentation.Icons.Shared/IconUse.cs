// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>A place a layout uses an icon by name.</summary>
/// <param name="Name">The icon's name.</param>
/// <param name="Start">Where the name starts in the layout's text.</param>
/// <param name="Length">How long the name's text is.</param>
[DebuggerDisplay("IconUse: {Name}")]
public sealed record IconUse(string Name, int Start, int Length);
