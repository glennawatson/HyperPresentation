// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>How the generated code makes one storyboard of a layout.</summary>
/// <param name="Property">The property the class exposes it as.</param>
/// <param name="Creation">The expression that makes it, as C# over the build method's locals.</param>
/// <param name="StartsShown">Whether it starts when the layout is first in a window.</param>
[DebuggerDisplay("StoryboardSpec: {Property}")]
internal sealed record StoryboardSpec(string Property, string Creation, bool StartsShown);
