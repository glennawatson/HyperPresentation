// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NET11_0_OR_GREATER
using System.Runtime.CompilerServices;
#else
using System.Diagnostics.CodeAnalysis;
#endif

namespace HyperPresentation.Controls.Sheets;

/// <summary>Says how render loops run on the runtime the program is on.</summary>
public static class RenderLoops
{
    /// <summary>Gets how render loops run here: on threads where the runtime can start them, and otherwise in turns.</summary>
    public static RenderLoopKind Default => For(HasThreads());

    /// <summary>Finds how render loops run on a runtime.</summary>
    /// <param name="hasThreads">Whether the runtime can start threads.</param>
    /// <returns>Threads where there are some, and otherwise turns.</returns>
    public static RenderLoopKind For(bool hasThreads) => hasThreads ? RenderLoopKind.Threads : RenderLoopKind.Turns;

    /// <summary>Finds whether loops of a kind run on threads of their own, which a browser has none of.</summary>
    /// <param name="loops">How the loops run.</param>
    /// <returns><see langword="true"/> when each loop is given a thread.</returns>
    [System.Runtime.Versioning.UnsupportedOSPlatformGuard("browser")]
    internal static bool RunOnThreads(RenderLoopKind loops) => loops == RenderLoopKind.Threads;

#if NET11_0_OR_GREATER
    /// <summary>Asks the runtime whether it can start threads.</summary>
    /// <returns><see langword="true"/> when it can.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HasThreads() => RuntimeFeature.IsMultithreadingSupported;
#else
    /// <summary>Finds whether the runtime can start threads by starting one, since .NET 10 has nothing that says so.</summary>
    /// <returns><see langword="true"/> when the thread started.</returns>
    [ExcludeFromCodeCoverage] // The refusal only happens on a runtime with no threads, which no test here runs on; For has the logic and its own test.
    private static bool HasThreads()
    {
        try
        {
            new Thread(static () => { }) { IsBackground = true }.Start();
            return true;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }
    }
#endif
}
