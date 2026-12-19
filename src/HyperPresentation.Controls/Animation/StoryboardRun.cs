// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Animation;

/// <summary>Where a storyboard's run is.</summary>
/// <param name="IsRunning">Whether it was started and has not ended.</param>
/// <param name="Began">The window's clock at its first frame, in seconds, or NaN before that frame.</param>
[DebuggerDisplay("StoryboardRun: running={IsRunning}, began {Began}")]
internal readonly record struct StoryboardRun(bool IsRunning, double Began);
