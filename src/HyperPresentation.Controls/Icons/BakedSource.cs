// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Icons;

/// <summary>Gives the baked bytes of one of a screen's icons, read straight from the end point's own program image, so nothing is copied until a size is drawn.</summary>
/// <param name="index">Which of the screen's icons, from zero, in the order of <see cref="BakedScreen.Names"/>.</param>
/// <returns>The baked bytes.</returns>
public delegate ReadOnlySpan<byte> BakedSource(int index);
