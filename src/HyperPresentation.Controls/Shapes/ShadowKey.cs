// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Shapes;

/// <summary>What one cached piece of a soft shadow looks like.</summary>
/// <param name="Reach">How far the shadow reaches past the box, in device pixels.</param>
/// <param name="Radius">The corner radius of the box that casts it.</param>
/// <param name="Color">The shadow colour at its darkest, as 0xAARRGGBB.</param>
/// <param name="Part">The piece.</param>
[DebuggerDisplay("ShadowKey: {Part} reach {Reach}")]
public readonly record struct ShadowKey(int Reach, int Radius, uint Color, ShadowPart Part);
