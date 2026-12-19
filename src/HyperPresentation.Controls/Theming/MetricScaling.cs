// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>Scales the sizes of controls.</summary>
internal static class MetricScaling
{
    /// <summary>Scales a size, never to less than one pixel.</summary>
    /// <param name="units">The size at a scale of one.</param>
    /// <param name="scale">The scale.</param>
    /// <returns>The size in device pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Scaled(double units, double scale) => Math.Max(1, (int)Math.Round(units * scale));
}
