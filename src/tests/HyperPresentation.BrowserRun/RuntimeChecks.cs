// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.BrowserRun;

/// <summary>Checks which runtime the page's program is on, and how it runs work.</summary>
internal static class RuntimeChecks
{
    /// <summary>Whether the build chose the Mono runtime for this page; BrowserRuntime.props defines the symbol for CoreCLR.</summary>
#if BROWSER_RUNTIME_CORECLR
    private const bool BuiltForMono = false;
#else
    private const bool BuiltForMono = true;
#endif

    /// <summary>Finds the program on the runtime it was built for, with every piece of work on the page's one thread and render loops that take turns.</summary>
    /// <returns>A task that completes when the work came back.</returns>
    internal static async Task RunsOnTheChosenRuntimeWithOneThreadAsync()
    {
        // Mono names itself in its core library; CoreCLR has no such type.
        var isMono = Type.GetType("Mono.RuntimeStructs") is not null;
        Expect.That(isMono == BuiltForMono, $"The program was built for {(BuiltForMono ? "Mono" : "CoreCLR")} and runs on {(isMono ? "Mono" : "CoreCLR")}.");
        Expect.That(RenderLoops.Default == RenderLoopKind.Turns, "A runtime with one thread should render in turns.");
        var thread = Environment.CurrentManagedThreadId;
        await Task.Yield();
        var pooled = await Task.Run(static () => Environment.CurrentManagedThreadId);
        Expect.That(Environment.CurrentManagedThreadId == thread && pooled == thread, "Everything should run on the page's one thread.");
    }
}
