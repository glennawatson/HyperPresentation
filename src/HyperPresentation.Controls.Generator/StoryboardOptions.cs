// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a layout writes for one storyboard, as far as it has been read.</summary>
/// <param name="Tracks">The tracks, as C# with a comma after all but the last.</param>
/// <param name="Settings">The settings of the storyboard, as C# for an object initializer.</param>
/// <param name="StartsShown">Whether it starts when the layout is first in a window.</param>
/// <param name="StartsWhen">The observable of the value that starts it, as C#, or empty for none.</param>
[DebuggerDisplay("StoryboardOptions: {Tracks}")]
internal readonly record struct StoryboardOptions(string Tracks, string Settings, bool StartsShown, string StartsWhen);
