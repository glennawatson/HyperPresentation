// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Models;

namespace HyperPresentation.Controls.Generator;

/// <summary>A property that asks for its pattern to be compiled ahead, as plain text so an unchanged one is not written again.</summary>
/// <param name="Declaration">The partial declarations that reach the property's type.</param>
/// <param name="Modifiers">The property's modifiers.</param>
/// <param name="Name">The property's name.</param>
/// <param name="Pattern">The pattern.</param>
[DebuggerDisplay("PatternModel: {Name} {Pattern}")]
internal sealed record PatternModel(PartialTypeDeclaration Declaration, string Modifiers, string Name, string Pattern);
