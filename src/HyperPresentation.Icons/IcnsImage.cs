// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>One image of an <c>.icns</c> file.</summary>
/// <param name="Type">The four character type code.</param>
/// <param name="Size">The side in pixels.</param>
[DebuggerDisplay("IcnsImage {Type} {Size}")]
public readonly record struct IcnsImage(string Type, int Size);
