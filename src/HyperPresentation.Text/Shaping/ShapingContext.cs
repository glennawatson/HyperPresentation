// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>The font and its layout tables used to shape one run.</summary>
/// <param name="Source">The font.</param>
/// <param name="Layout">The font's layout tables.</param>
[System.Diagnostics.DebuggerDisplay("ShapingContext: {Source}")]
public readonly record struct ShapingContext(ShapingFont Source, OtFontLayout Layout);
