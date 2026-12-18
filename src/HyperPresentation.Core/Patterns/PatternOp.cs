// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Patterns;

/// <summary>What one instruction of a compiled pattern does.</summary>
public enum PatternOp
{
    /// <summary>Takes one given character.</summary>
    Character = 0,

    /// <summary>Takes one character of a set.</summary>
    Set = 1,

    /// <summary>Takes any character but a line feed.</summary>
    Any = 2,

    /// <summary>Goes two ways, the first preferred.</summary>
    Split = 3,

    /// <summary>Goes elsewhere.</summary>
    Jump = 4,

    /// <summary>Goes on only at a place of one kind.</summary>
    Anchor = 5,

    /// <summary>Ends a match.</summary>
    Match = 6,
}
