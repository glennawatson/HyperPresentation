// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>An edit the user makes to a property in a <see cref="PropertyGrid"/>.</summary>
/// <param name="Name">The property's name.</param>
/// <param name="Value">Its new value as text, written as <see cref="PropertyItem.Value"/> is.</param>
[DebuggerDisplay("PropertyEdit: {Name} = {Value}")]
public readonly record struct PropertyEdit(string Name, string Value);
