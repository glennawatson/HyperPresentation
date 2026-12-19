// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How far round a sheet view shows its sheets, such as a page that was scanned sideways.</summary>
public enum SheetRotation
{
    /// <summary>The sheets are the way up their source has them.</summary>
    None = 0,

    /// <summary>A quarter turn to the right.</summary>
    Clockwise = 1,

    /// <summary>Half way round.</summary>
    UpsideDown = 2,

    /// <summary>A quarter turn to the left.</summary>
    CounterClockwise = 3,
}
