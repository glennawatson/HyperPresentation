// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What a kept run of text shows.</summary>
/// <param name="Text">The text.</param>
/// <param name="Style">The style.</param>
/// <param name="Color">The colour as 0xAARRGGBB.</param>
[DebuggerDisplay("TextRunKey: {Text}")]
internal readonly record struct TextRunKey(string Text, TextStyle Style, uint Color);
