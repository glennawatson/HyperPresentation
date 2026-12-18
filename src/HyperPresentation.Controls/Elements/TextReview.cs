// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>What a field keeps after its <see cref="TextEditHandler"/> has been asked about an edit.</summary>
/// <param name="Text">The text to keep, or <see langword="null"/> when the handler refused the edit.</param>
/// <param name="Caret">The caret to keep.</param>
[DebuggerDisplay("TextReview: caret {Caret}, text {Text}")]
public readonly record struct TextReview(string? Text, int Caret);
