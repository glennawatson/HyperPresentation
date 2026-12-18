// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>What happens to a dmabuf pool.</summary>
internal enum PoolStep
{
    /// <summary>New frames are given to the pool.</summary>
    Frames = 0,

    /// <summary>The compositor made a buffer.</summary>
    Created = 1,

    /// <summary>The compositor could not make one.</summary>
    Failed = 2,

    /// <summary>A frame buffer is taken to draw into.</summary>
    Take = 3,

    /// <summary>The compositor is done with a buffer.</summary>
    Done = 4,

    /// <summary>The pool lets its buffers go.</summary>
    Release = 5,

    /// <summary>The compositor names a format.</summary>
    Format = 6,

    /// <summary>An event for an object the pool does not know.</summary>
    Stranger = 7,
}
