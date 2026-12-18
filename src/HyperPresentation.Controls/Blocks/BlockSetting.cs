// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What the lines of a list's blocks were set for; when any of it changes, every block is set again.</summary>
/// <param name="Typography">How the text is set.</param>
/// <param name="Width">The width a line may take.</param>
/// <param name="TextSize">The window's body text size, which the typography's own size defers to.</param>
[DebuggerDisplay("BlockSetting: {Width} px at {TextSize}")]
public readonly record struct BlockSetting(TextTypography Typography, double Width, int TextSize);
