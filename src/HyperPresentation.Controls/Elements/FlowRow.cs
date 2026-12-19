// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One row of a panel whose children flow.</summary>
/// <param name="First">The index of the row's first child.</param>
/// <param name="End">The index after the row's last child.</param>
/// <param name="Height">The height of its tallest child.</param>
[DebuggerDisplay("FlowRow: {First} to {End}, {Height} high")]
internal readonly record struct FlowRow(int First, int End, double Height);
