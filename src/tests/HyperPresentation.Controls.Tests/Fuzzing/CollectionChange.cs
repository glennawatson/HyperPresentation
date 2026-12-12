// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A change a fuzz test makes to a bound collection.</summary>
public enum CollectionChange
{
    /// <summary>Adds an item at the end.</summary>
    Add = 0,

    /// <summary>Inserts an item.</summary>
    Insert = 1,

    /// <summary>Removes an item.</summary>
    Remove = 2,

    /// <summary>Moves an item.</summary>
    Move = 3,

    /// <summary>Replaces an item.</summary>
    Replace = 4,

    /// <summary>Removes every item.</summary>
    Clear = 5,

    /// <summary>Binds a new, empty collection.</summary>
    NewCollection = 6,

    /// <summary>Binds no collection.</summary>
    NoCollection = 7,
}
