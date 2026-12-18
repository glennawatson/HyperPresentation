// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Hands work to the main thread's dispatch queue, which AppKit's run loop serves, in its modal modes too.</summary>
internal static class MainQueue
{
    /// <summary>Runs work on the main thread when its run loop next turns.</summary>
    /// <param name="work">The work, which must not throw.</param>
    internal static unsafe void Post(Action work)
    {
        // The header's dispatch_get_main_queue() is the address of this symbol.
        var queue = NativeLibrary.GetExport(NativeLibrary.Load(NativeMethods.SystemLibrary), "_dispatch_main_q");
        NativeMethods.DispatchAsync(queue, GCHandle.ToIntPtr(GCHandle.Alloc(work)), &Run);
    }

    /// <summary>Runs the posted work and frees its handle.</summary>
    /// <param name="context">The handle of the work.</param>
    [UnmanagedCallersOnly]
    private static void Run(nint context)
    {
        var handle = GCHandle.FromIntPtr(context);
        var work = (Action)handle.Target!;
        handle.Free();
        work();
    }
}
