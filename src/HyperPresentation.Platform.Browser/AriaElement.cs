// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>One element of the accessible tree as the page's ARIA mirror shows it.</summary>
/// <param name="Role">The ARIA role, or empty for an element with no meaning of its own.</param>
/// <param name="Label">The <c>aria-label</c>, or empty for an element that is named by its text.</param>
/// <param name="Text">The element's own text, or empty.</param>
/// <param name="Description">The <c>aria-description</c>, or empty.</param>
/// <param name="Attributes">The other ARIA attributes, one <c>name=value</c> on each line.</param>
[DebuggerDisplay("AriaElement: {Role} {Label}{Text}")]
public readonly record struct AriaElement(string Role, string Label, string Text, string Description, string Attributes);
