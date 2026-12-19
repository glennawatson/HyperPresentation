// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Where the open list of a combo box is scrolled to.</summary>
/// <param name="First">The first row shown.</param>
/// <param name="IsDragging">Whether the pointer holds its scroll bar.</param>
[DebuggerDisplay("DropDownScroll: from {First}")]
internal readonly record struct DropDownScroll(int First, bool IsDragging);
