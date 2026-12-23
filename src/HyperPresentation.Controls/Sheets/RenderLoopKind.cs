// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a <see cref="RenderScheduler"/> runs the loops that render its tiles.</summary>
public enum RenderLoopKind
{
    /// <summary>Each loop has a thread of its own and waits on it for work. This is what a desktop runtime uses.</summary>
    Threads = 0,

    /// <summary>
    /// Each loop is a task on the caller's thread that renders one tile and then gives the thread back. This is what a runtime
    /// with one thread uses, such as WebAssembly in a browser.
    /// </summary>
    Turns = 1,
}
