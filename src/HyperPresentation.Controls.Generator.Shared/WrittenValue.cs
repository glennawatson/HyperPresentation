// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>A value as a layout writes it, read off the stream: its kind, its text and its place.</summary>
/// <param name="Kind">The value's first token.</param>
/// <param name="Text">A string's text, a number's digits, <c>true</c> or <c>false</c>, or empty for an object, an array or <c>null</c>.</param>
/// <param name="Span">The value's place in the file.</param>
internal readonly record struct WrittenValue(JsonTokenType Kind, string Text, TextSpan Span)
{
    /// <summary>Gets a value indicating whether the value is a string.</summary>
    internal bool IsString => Kind == JsonTokenType.String;
}
