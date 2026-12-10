// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Keeps D-Bus calls that the caller may stop waiting for from leaving an unread failure behind.</summary>
internal static class DBusCalls
{
    /// <summary>
    /// Reads a call's failure whenever it comes. A call cut short by a timeout or a cancellation keeps running, and fails once its
    /// connection closes; with nothing reading that failure, .NET reports it to <see cref="TaskScheduler.UnobservedTaskException"/>.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The same call, to wait on.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task ObserveFailure(Task call) => ObserveFailure(call, static _ => { });

    /// <summary>Hands a call's failure, whenever it comes, to a reader, which marks it read.</summary>
    /// <param name="call">The call.</param>
    /// <param name="read">Takes the failure; the caller who stopped waiting has nothing more to do with it.</param>
    /// <returns>The same call, to wait on.</returns>
    internal static Task ObserveFailure(Task call, Action<AggregateException> read)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(read);
        _ = call.ContinueWith(
            static (done, reader) => ((Action<AggregateException>)reader!)(done.Exception!),
            read,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        return call;
    }
}
