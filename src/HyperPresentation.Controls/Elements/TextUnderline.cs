// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A run of a field's text drawn underlined in the error colour, as a spell checker marks a word it does not know.</summary>
/// <param name="Start">Where the run starts, in characters of the field's text.</param>
/// <param name="Length">How many characters it holds; a run of none, or one outside the text, is not drawn.</param>
[DebuggerDisplay("TextUnderline: {Start}, {Length}")]
public readonly record struct TextUnderline(int Start, int Length);
