// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What fills the bar of the value or lightness of a wheel.</summary>
/// <param name="Rgb">The colour at full value or half lightness.</param>
/// <param name="Model">The model.</param>
[DebuggerDisplay("LevelFill: {Rgb}, {Model}")]
public readonly record struct LevelFill(uint Rgb, ColorModel Model);
