// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What fills the area when it is a square of a hue.</summary>
/// <param name="Hue">The hue in degrees.</param>
/// <param name="Model">The model.</param>
[DebuggerDisplay("SquareFill: hue {Hue}, {Model}")]
public readonly record struct SquareFill(float Hue, ColorModel Model);
