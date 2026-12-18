// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>A stretch of a layout file, in the plain numbers a generator can keep and compare.</summary>
/// <param name="Path">The file's path.</param>
/// <param name="Start">The first character's place in the text.</param>
/// <param name="Length">The number of characters.</param>
/// <param name="Line">The line the stretch starts on, from zero.</param>
/// <param name="Column">The column it starts at, from zero.</param>
/// <param name="EndLine">The line it ends on, from zero.</param>
/// <param name="EndColumn">The column it ends at, from zero.</param>
[DebuggerDisplay("Place: {Path} {Line}:{Column}")]
public sealed record Place(string Path, int Start, int Length, int Line, int Column, int EndLine, int EndColumn);
