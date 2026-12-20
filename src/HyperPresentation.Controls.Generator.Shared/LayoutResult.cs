// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>What reading one layout gives.</summary>
/// <param name="Spec">The class to write, or <see langword="null"/> for a layout with an error.</param>
/// <param name="Unfinished">The class to declare for a layout with an error, or <see langword="null"/> when it cannot be told or another layout builds it.</param>
[DebuggerDisplay("LayoutResult: {Spec} {Unfinished}")]
internal sealed record LayoutResult(ViewSpec? Spec, UnfinishedView? Unfinished);
