// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>A range of the text an input method was given.</summary>
/// <param name="Start">Where it starts, in UTF-16 characters.</param>
/// <param name="Length">How many characters it holds.</param>
[DebuggerDisplay("SurroundingRange {Start} for {Length}")]
[SupportedOSPlatform("windows")]
public readonly record struct SurroundingRange(int Start, int Length);
