// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a tab shows.</summary>
/// <param name="Text">The label; empty for an icon alone.</param>
/// <param name="Image">The icon before the label, or <see langword="null"/> for none.</param>
/// <param name="IsClosable">Whether the tab has a close button.</param>
[DebuggerDisplay("TabFace: {Text}")]
public readonly record struct TabFace(string Text, IconImage? Image, bool IsClosable);
