// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>What the start of a baked icon says.</summary>
/// <param name="Target">The end point the icon is baked for.</param>
/// <param name="IsMask">Whether the icon is a mask of one byte of opacity a pixel, drawn in the control's colour; otherwise it is premultiplied BGRA.</param>
/// <param name="LevelCount">How many sizes are baked.</param>
/// <param name="Id">The identity of the icon's content, the same for the same pixels, so screens that share an icon share what is held for it.</param>
/// <param name="Length">The length of the whole baked icon in bytes.</param>
[DebuggerDisplay("BakedHeader: {Target} {LevelCount} sizes")]
public readonly record struct BakedHeader(BakeTarget Target, bool IsMask, int LevelCount, long Id, int Length);
