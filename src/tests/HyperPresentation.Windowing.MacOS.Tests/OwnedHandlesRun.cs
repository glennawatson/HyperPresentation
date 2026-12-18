// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Windowing.Tests;

/// <summary>What a scope of owned handles did in one run, read after the scope ended. A scope is a ref struct, which an async test cannot hold, so runs happen here.</summary>
/// <param name="Made">The non-zero handles offered to the scope, oldest first, including any it refused.</param>
/// <param name="Released">The handles given back, in order.</param>
/// <param name="CountBeforeDispose">The number of handles the scope held before it was disposed.</param>
/// <param name="Refused">Whether an add past the room was refused.</param>
internal sealed record OwnedHandlesRun(List<nint> Made, List<nint> Released, int CountBeforeDispose, bool Refused)
{
    /// <summary>The room the scope under test has.</summary>
    internal const int Room = 4;

    /// <summary>Adds handles to a scope that has <see cref="Room"/> and disposes it twice.</summary>
    /// <param name="handles">The handles to add in order; a 0 stands for a create that failed.</param>
    /// <returns>What happened.</returns>
    internal static OwnedHandlesRun Of(IReadOnlyList<nint> handles)
    {
        var released = new List<nint>();
        var made = new List<nint>();
        var refused = false;
        var owned = new OwnedHandles<RecordingReleaser>(new RecordingReleaser(released), stackalloc nint[Room]);
        foreach (var handle in handles)
        {
            if (handle != 0)
            {
                made.Add(handle);
            }

            try
            {
                _ = owned.Add(handle);
            }
            catch (InvalidOperationException)
            {
                refused = true;
            }
        }

        var count = owned.Count;
        owned.Dispose();
        owned.Dispose();
        return new(made, released, count, refused);
    }
}
