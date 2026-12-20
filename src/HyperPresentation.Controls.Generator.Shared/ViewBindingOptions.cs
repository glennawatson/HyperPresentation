// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>What an <c>itemViews</c>, <c>contentView</c> or interaction binding asks for.</summary>
/// <param name="Path">The view model path.</param>
/// <param name="Span">Where the path is.</param>
/// <param name="View">The class of the one view to use, or empty to pick by type.</param>
/// <param name="Selected">The path of the selected item, or empty.</param>
[DebuggerDisplay("ViewBindingOptions: {Path}")]
internal sealed record ViewBindingOptions(string Path, TextSpan Span, string View, string Selected);
