// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>A literal a layout writes into an element's property, and where.</summary>
/// <param name="Value">The value as the limits see it.</param>
/// <param name="Span">The value's place in the file.</param>
internal sealed record WrittenLiteral(object? Value, TextSpan Span);
