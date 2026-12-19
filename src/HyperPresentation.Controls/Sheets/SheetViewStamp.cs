// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What the render requests of a view were made for, so the same view keeps its generation and a changed one starts a new one.</summary>
/// <param name="SourceId">The source.</param>
/// <param name="Viewport">The part of the layout in view.</param>
/// <param name="ScaleKey">The quantised scale.</param>
/// <param name="ToneId">The tone.</param>
[DebuggerDisplay("SheetViewStamp: source {SourceId} at {ScaleKey}")]
public readonly record struct SheetViewStamp(int SourceId, LayoutRect Viewport, int ScaleKey, int ToneId)
{
    /// <summary>Gets how the sheets are turned.</summary>
    public SheetRotation Rotation { get; init; }
}
