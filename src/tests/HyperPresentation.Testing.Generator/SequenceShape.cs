// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Generator;

/// <summary>The kind of sequence a generated array of items is passed as.</summary>
internal enum SequenceShape
{
    /// <summary>The array itself.</summary>
    Array = 0,

    /// <summary>A list or collection interface the array implements.</summary>
    Interface = 1,

    /// <summary>A set built from the array.</summary>
    Set = 2,

    /// <summary>A span over the array.</summary>
    Span = 3,

    /// <summary>A read-only span over the array.</summary>
    ReadOnlySpan = 4,

    /// <summary>A memory over the array.</summary>
    Memory = 5,

    /// <summary>A read-only memory over the array.</summary>
    ReadOnlyMemory = 6,

    /// <summary>A list copied from the array.</summary>
    List = 7,
}
