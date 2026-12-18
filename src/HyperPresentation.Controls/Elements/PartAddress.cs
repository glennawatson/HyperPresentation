// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Where a part's identifier points.</summary>
/// <param name="Owner">The element that has the part.</param>
/// <param name="Index">The part's place among its element's parts.</param>
[DebuggerDisplay("PartAddress: {Index}")]
public readonly record struct PartAddress(IAccessibleParts Owner, int Index);
