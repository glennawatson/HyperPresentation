// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a layout writes for one track of a storyboard, as far as it has been read.</summary>
/// <param name="Element">The name of the element that moves.</param>
/// <param name="Property">The property that moves.</param>
/// <param name="To">The value it ends at.</param>
/// <param name="Settings">The other settings, as C# for an object initializer.</param>
[DebuggerDisplay("TrackOptions: {Element} {Property}")]
internal readonly record struct TrackOptions(WrittenValue Element, WrittenValue Property, WrittenValue To, string Settings);
