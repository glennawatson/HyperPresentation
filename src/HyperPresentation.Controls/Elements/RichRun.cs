// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A run of a <see cref="RichLabel"/>'s text shown one way.</summary>
/// <param name="Text">The text, without its marks.</param>
/// <param name="Kind">How it is shown.</param>
/// <param name="Target">What a link opens; empty for other kinds.</param>
[DebuggerDisplay("RichRun: {Kind} {Text}")]
internal readonly record struct RichRun(string Text, RichRunKind Kind, string Target);
