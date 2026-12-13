// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Generator;

/// <summary>How a generated call makes one value.</summary>
internal enum RecipeKind
{
    /// <summary>Takes it from a generator a test class supplies.</summary>
    Supply = 0,

    /// <summary>Takes a maker from a generator a test class supplies, and makes the value from the call's scope.</summary>
    ScopedSupply = 1,

    /// <summary>Picks an enumeration's defined values, and now and then one it does not define.</summary>
    Enumeration = 2,

    /// <summary>Makes a nullable value type's value, or none now and then.</summary>
    Nullable = 3,

    /// <summary>Makes an array, a span, a memory, a list or a set of generated items.</summary>
    Sequence = 4,

    /// <summary>Makes a span or memory of characters from generated text.</summary>
    TextSpan = 5,

    /// <summary>Calls the type's widest public constructor with generated arguments.</summary>
    Constructed = 6,

    /// <summary>Takes a value type's default, as it declares no constructor.</summary>
    Default = 7,

    /// <summary>Makes an array, a span, a memory, a list or a set of a few items each built by its own plan.</summary>
    BuiltSequence = 8,
}
