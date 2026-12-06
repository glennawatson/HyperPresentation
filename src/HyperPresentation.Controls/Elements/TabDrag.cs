// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A captured tab press, with a destination only after it has moved.</summary>
/// <param name="Page">The captured page.</param>
/// <param name="X">The pointer's initial x coordinate.</param>
/// <param name="Y">The pointer's initial y coordinate.</param>
/// <param name="Target">The drop index, or -1 until the drag crosses its threshold.</param>
[DebuggerDisplay("TabDrag {Page.Header} to {Target}")]
internal readonly record struct TabDrag(TabPage Page, double X, double Y, int Target);
