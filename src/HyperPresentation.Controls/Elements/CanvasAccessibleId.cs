// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The mounted tree and original identifier behind a window-wide identifier.</summary>
/// <param name="Mount">The mount.</param>
/// <param name="Id">The original node identifier.</param>
[DebuggerDisplay("CanvasAccessibleId {Mount.Canvas.Name}: {Id}")]
internal readonly record struct CanvasAccessibleId(CanvasAccessibilityMount Mount, int Id);
