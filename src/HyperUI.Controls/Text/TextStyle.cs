// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperUI.Controls.Text;

/// <summary>How a run of interface text looks.</summary>
/// <param name="Size">The text size in device pixels.</param>
/// <param name="Weight">The weight.</param>
[DebuggerDisplay("TextStyle: {Size} px {Weight}")]
public readonly record struct TextStyle(int Size, TextWeight Weight);
