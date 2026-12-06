// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>What the fake Wayland compositor does when asked to make a buffer of a GPU image.</summary>
internal enum FakeDmabufAnswer
{
    /// <summary>It makes the buffer.</summary>
    Created = 0,

    /// <summary>It refuses.</summary>
    Failed = 1,

    /// <summary>It does not answer.</summary>
    Silent = 2,
}
