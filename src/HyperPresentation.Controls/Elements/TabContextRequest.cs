// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A context action requested on a tab header, such as a right click.</summary>
/// <param name="Page">The tab's page.</param>
/// <param name="Index">Its zero-based index.</param>
/// <param name="X">The pointer's x coordinate in window pixels.</param>
/// <param name="Y">The pointer's y coordinate in window pixels.</param>
[DebuggerDisplay("TabContextRequest {Index} at ({X}, {Y})")]
public readonly record struct TabContextRequest(TabPage Page, int Index, double X, double Y);
