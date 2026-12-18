// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>How the fluent methods of one element take it and give it back.</summary>
/// <param name="Self">The type written for the element: the type itself, or the method's type parameter.</param>
/// <param name="TypeParameter">The type parameter's list, or empty.</param>
/// <param name="Constraint">The constraint clause, or empty.</param>
/// <param name="Name">The element type, fully qualified.</param>
/// <param name="Access">The methods' accessibility.</param>
[DebuggerDisplay("FluentTarget: {Name}")]
internal sealed record FluentTarget(string Self, string TypeParameter, string Constraint, string Name, string Access);
