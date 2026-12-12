// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>A binding's path with the converter its values go through, used only while one layout is read.</summary>
/// <param name="Path">The path, giving the converter's results when there is one.</param>
/// <param name="Converter">The converter, or <see langword="null"/> for none.</param>
[DebuggerDisplay("ConvertedPath: {Path.Observable}")]
internal sealed record ConvertedPath(PathPlan Path, Converter? Converter);
