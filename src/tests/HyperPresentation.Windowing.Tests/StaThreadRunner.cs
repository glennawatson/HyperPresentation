// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Runs work on a thread of its own with a single threaded COM apartment, which the shell's dialogs need.</summary>
[SupportedOSPlatform("windows")]
internal static class StaThreadRunner
{
    /// <summary>Runs work on a new single threaded apartment thread.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>A task that completes with the result of the work, or its error.</returns>
    internal static Task<T> RunAsync<T>(Func<T> work)
    {
        var job = new Job<T>(work, new(TaskCreationOptions.RunContinuationsAsynchronously));
        var thread = new Thread(static state => ((Job<T>)state!).Run()) { IsBackground = true };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(job);
        return job.Source.Task;
    }

    /// <summary>One piece of work and the task that reports it.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="Work">The work.</param>
    /// <param name="Source">Completes with the result.</param>
    private sealed record Job<T>(Func<T> Work, TaskCompletionSource<T> Source)
    {
        /// <summary>Runs the work and reports its result or its error.</summary>
        internal void Run()
        {
            try
            {
                Source.SetResult(Work());
            }
            catch (Exception ex)
            {
                Source.SetException(ex);
            }
        }
    }
}
