// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Where a sheet view that scrolls by itself has got to between frames.</summary>
/// <param name="IsMoving">Whether the last frame scrolled, so the time since it counts.</param>
/// <param name="At">When the last frame scrolled, as a timestamp of the host's time provider.</param>
/// <param name="Owed">The distance owed but not scrolled yet, while whole lines are stepped.</param>
/// <param name="Push">How far the reader has scrolled past the edge of a row shown alone, before it turns.</param>
[DebuggerDisplay("SheetTravel: moving {IsMoving}, owed {Owed}, push {Push}")]
public readonly record struct SheetTravel(bool IsMoving, long At, double Owed, double Push);
