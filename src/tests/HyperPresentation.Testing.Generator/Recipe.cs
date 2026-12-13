// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Testing.Generator;

/// <summary>How a generated call makes one value of a type, planned before any code is written.</summary>
/// <param name="Kind">How the value is made.</param>
/// <param name="TypeName">The value's type, fully qualified.</param>
/// <param name="Generator">The generator expression a supplied, enumerated or text value is drawn from; empty otherwise.</param>
/// <param name="Shape">The kind of sequence a sequence or text span is passed as.</param>
/// <param name="Parts">The recipes of a constructor's arguments, a sequence's item or a nullable value's underlying value.</param>
[DebuggerDisplay("Recipe: {Kind} {TypeName}")]
internal sealed record Recipe(RecipeKind Kind, string TypeName, string Generator, SequenceShape Shape, Recipe[] Parts)
{
    /// <summary>Gets whether the value is drawn from one generator with nothing made around it, so it can be an array's item.</summary>
    internal bool IsDrawn => Kind is RecipeKind.Supply or RecipeKind.Enumeration;
}
