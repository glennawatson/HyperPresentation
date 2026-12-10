// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Runs work on the main thread, where AppKit answers, while the test host's AppKit loop runs there.</summary>
internal static class MainThread
{
    /// <summary>Gets a value indicating whether the test host runs an AppKit loop on the main thread, which only the .NET 11 test app does.</summary>
    internal static bool HasAppKitLoop =>
#if APPKIT_TEST_HOST
        true;
#else
        false;
#endif

    /// <summary>Runs work on the main thread and gives back what it returned or threw.</summary>
    /// <typeparam name="T">What the work returns.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>A task that completes with the work's result.</returns>
    internal static Task<T> RunAsync<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        NSApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                done.SetResult(work());
            }
            catch (Exception exception)
            {
                done.SetException(exception);
            }
        });
        return done.Task;
    }
}
