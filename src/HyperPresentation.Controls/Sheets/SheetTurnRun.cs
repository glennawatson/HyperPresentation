// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A turn from one row to another that is playing.</summary>
/// <param name="IsRunning">Whether it is still playing.</param>
/// <param name="Turn">How it turns.</param>
/// <param name="Started">When it started, as a timestamp of the host's time provider.</param>
/// <param name="LeavingX">How far across the view was scrolled over the row it leaves.</param>
/// <param name="LeavingY">How far down the view was scrolled over the row it leaves.</param>
/// <param name="Progress">How far it has played, from 0 to 1, starting and ending gently.</param>
[DebuggerDisplay("SheetTurnRun: {Turn} at {Progress}, running={IsRunning}")]
public readonly record struct SheetTurnRun(bool IsRunning, SheetTurn Turn, long Started, double LeavingX, double LeavingY, double Progress);
