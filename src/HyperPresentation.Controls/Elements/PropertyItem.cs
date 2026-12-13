// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One property a <see cref="PropertyGrid"/> shows and edits.</summary>
/// <param name="Category">The heading the property is listed under; empty for none.</param>
/// <param name="Name">The property's name, shown beside its editor and spoken as the editor's name.</param>
/// <param name="Kind">What it holds, which picks its editor.</param>
/// <param name="Value">Its value as text: the text, a number in the invariant culture, <c>true</c> or <c>false</c>, or the choice.</param>
/// <param name="Choices">The choices of a <see cref="PropertyKind.Choice"/> property; empty for other kinds.</param>
/// <param name="IsReadOnly">Whether the user can see but not change it.</param>
[DebuggerDisplay("PropertyItem: {Name} = {Value}")]
public sealed record PropertyItem(string Category, string Name, PropertyKind Kind, string Value, IReadOnlyList<string> Choices, bool IsReadOnly);
