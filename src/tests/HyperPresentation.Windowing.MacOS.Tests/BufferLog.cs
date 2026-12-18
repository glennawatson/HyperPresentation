// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Records the buffers a test made and disposed, in order.</summary>
internal sealed class BufferLog
{
    /// <summary>Gets what happened, such as <c>create 4096</c> or <c>dispose 4096</c>.</summary>
    internal List<string> Events { get; } = [];

    /// <summary>Gets or sets the number of buffers made and not yet disposed.</summary>
    internal int Live { get; set; }
}
