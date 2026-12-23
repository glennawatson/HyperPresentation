// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>A part of a script and how often the browser ran it.</summary>
/// <param name="Start">Where the part starts, in UTF-16 characters from the start of the script.</param>
/// <param name="End">Where the part ends, one past its last character.</param>
/// <param name="Count">How often it ran.</param>
[DebuggerDisplay("CoveredRange [{Start}, {End}) ran {Count}")]
internal readonly record struct CoveredRange(int Start, int End, int Count);
