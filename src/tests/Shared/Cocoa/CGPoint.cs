// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Core Graphics' point.</summary>
/// <param name="X">The x.</param>
/// <param name="Y">The y.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct CGPoint(double X, double Y)
{
    /// <summary>Gets the origin.</summary>
    internal static CGPoint Empty => default;
}
