// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Where a command buffer is. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlCommandBufferStatus : long
{
    /// <summary><c>NotEnqueued</c>.</summary>
    NotEnqueued = 0,

    /// <summary><c>Enqueued</c>.</summary>
    Enqueued = 1,

    /// <summary><c>Committed</c>.</summary>
    Committed = 2,

    /// <summary><c>Scheduled</c>.</summary>
    Scheduled = 3,

    /// <summary><c>Completed</c>.</summary>
    Completed = 4,

    /// <summary><c>Error</c>.</summary>
    Error = 5,
}
