// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>A line of a script that holds code, and how often the browser ran it.</summary>
/// <param name="Line">The line's number, the first being 1.</param>
/// <param name="Hits">How often it ran.</param>
[DebuggerDisplay("LineHits {Line} ran {Hits}")]
internal readonly record struct LineHits(int Line, int Hits);
