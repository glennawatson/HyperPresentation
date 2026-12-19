// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a notice shows.</summary>
/// <param name="Tone">The tone: 0 information, 1 success, 2 warning, 3 error.</param>
/// <param name="Title">The heading.</param>
/// <param name="Message">The message.</param>
/// <param name="IsClosable">Whether it has a close button.</param>
[DebuggerDisplay("InfoBarFace: {Tone} {Title}")]
public readonly record struct InfoBarFace(int Tone, string Title, string Message, bool IsClosable)
{
    /// <summary>Gets the width kept at the notice's end, before its close button, for its actions.</summary>
    public double Actions { get; init; }

    /// <summary>Gets the state of the close button.</summary>
    public ControlState Close { get; init; } = ControlState.Flat;

    /// <summary>Gets a value indicating whether the notice is a band across the window, with square corners and one line under it.</summary>
    public bool IsBand { get; init; }
}
