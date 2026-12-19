// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>How far down which sheet the top of a sheet view is, at any zoom, so an app can keep someone's place and go back to it.</summary>
/// <param name="Sheet">The sheet at the top of the view.</param>
/// <param name="Down">How far down the sheet, from 0 at its top to 1 at its foot.</param>
[DebuggerDisplay("SheetSpot: {Down} down {Sheet}")]
public readonly record struct SheetSpot(int Sheet, double Down);
