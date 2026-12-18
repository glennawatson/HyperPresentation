// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLCommandBufferStatus</c>, in the order of Apple's table: the last two are final. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalCommandBufferStatus
{
    /// <summary>Not yet in the queue.</summary>
    NotEnqueued = 0,

    /// <summary>Waiting in the queue.</summary>
    Enqueued = 1,

    /// <summary>Committed to run on the GPU.</summary>
    Committed = 2,

    /// <summary>Scheduled on the GPU.</summary>
    Scheduled = 3,

    /// <summary>Finished on the GPU.</summary>
    Completed = 4,

    /// <summary>Stopped by an error.</summary>
    Error = 5,
}
