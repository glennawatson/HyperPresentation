// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>A script a page loaded, with what the browser ran of it.</summary>
/// <param name="Source">The script's text.</param>
/// <param name="Ranges">The parts of it the browser counted.</param>
[DebuggerDisplay("RanScript: {Source.Length} characters, {Ranges.Count} ranges")]
internal sealed record RanScript(string Source, IReadOnlyList<CoveredRange> Ranges);
