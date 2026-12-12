// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// What reading a layout gave, as plain values the build can cache: the class to write, unless an error stops it, and every
/// problem found.
/// </summary>
/// <param name="Spec">The class to write, or <see langword="null"/> when an error was found.</param>
/// <param name="Problems">The problems.</param>
[DebuggerDisplay("LayoutResult: {Problems.Count} problems")]
internal sealed record LayoutResult(ViewSpec? Spec, EquatableArray<DiagnosticInfo> Problems);
