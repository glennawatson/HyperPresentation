// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Animation;

/// <summary>The storyboards started in a tree that is in no window, which run once it is in one.</summary>
/// <param name="Boards">The storyboards, in the order they were started.</param>
[DebuggerDisplay("WaitingStoryboards: {Boards.Count}")]
internal sealed record WaitingStoryboards(List<Storyboard> Boards);
