// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Text an input method took away beside the cursor, of the text in <see cref="TextInputState.SurroundingText"/>.</summary>
/// <param name="Before">The UTF-16 characters taken before the cursor.</param>
/// <param name="After">The UTF-16 characters taken after it.</param>
[DebuggerDisplay("SurroundingDeletion {Before} before, {After} after")]
public readonly record struct SurroundingDeletion(int Before, int After);
