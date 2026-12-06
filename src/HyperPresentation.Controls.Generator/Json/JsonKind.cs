// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Json;

/// <summary>The kinds of JSON value.</summary>
internal enum JsonKind
{
    /// <summary>An object of named members.</summary>
    Object = 0,

    /// <summary>An array of values.</summary>
    Array = 1,

    /// <summary>A string.</summary>
    String = 2,

    /// <summary>A number.</summary>
    Number = 3,

    /// <summary>The literal true.</summary>
    True = 4,

    /// <summary>The literal false.</summary>
    False = 5,

    /// <summary>The literal null.</summary>
    Null = 6,
}
