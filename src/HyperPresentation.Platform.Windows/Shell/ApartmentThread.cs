// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>Runs Shell work that needs a single threaded COM apartment, whichever apartment the calling thread is in.</summary>
/// <remarks>Internal: it only serves this assembly's Shell dialogs.</remarks>
[SupportedOSPlatform("windows")]
internal static class ApartmentThread
{
    /// <summary>The message that ends a thread's message loop.</summary>
    private const uint QuitMessage = 0x0012;

    /// <summary>Every kind of queued or sent message.</summary>
    private const uint AllInput = 0x04FF;

    /// <summary>Also wake for input that was already in the queue.</summary>
    private const uint InputAvailable = 0x0004;

    /// <summary>Take the message off the queue.</summary>
    private const uint RemoveMessage = 1;

    /// <summary>The size of a 64 bit <c>MSG</c>.</summary>
    private const int MessageSize = 48;

    /// <summary>Where a 64 bit <c>MSG</c> holds its message number.</summary>
    private const int MessageNumberOffset = 8;

    /// <summary>The longest wait before looking whether the work has ended, for when the wake message did not arrive.</summary>
    private const uint WaitMilliseconds = 100;

    /// <summary>
    /// Runs work on the calling thread when it is in a single threaded apartment. Otherwise runs it on a new thread that is, and keeps
    /// dispatching the caller's messages until it ends, because a dialog owned by one of the caller's windows sends that window messages.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>The result of the work.</returns>
    internal static T Run<T>(Func<T> work)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            return work();
        }

        // Windows gives a thread its message queue on its first message call and loses what is posted to it before that, so the queue
        // is made before the work can post anything back.
        MakeMessageQueue();
        var job = new Job<T>(work, NativeMethods.GetCurrentThreadId());
        var thread = new Thread(static state => ((Job<T>)state!).Run()) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(job);
        PumpUntilEnded(job);
        job.Failure?.Throw();
        return job.Result!;
    }

    /// <summary>Makes the calling thread's message queue, when it has none, by looking at it without taking anything off.</summary>
    private static void MakeMessageQueue()
    {
        const uint keepMessage = 0;
        Span<byte> message = stackalloc byte[MessageSize];
        _ = NativeMethods.PeekMessage(message, 0, 0, 0, keepMessage);
    }

    /// <summary>Dispatches the calling thread's messages until the job has ended.</summary>
    /// <typeparam name="T">The type of the job's result.</typeparam>
    /// <param name="job">The job, which a request to quit is passed on to so that its dialog closes.</param>
    private static void PumpUntilEnded<T>(Job<T> job)
    {
        Span<byte> message = stackalloc byte[MessageSize];
        var quit = false;
        nuint exitCode = 0;
        while (!job.Ended)
        {
            _ = NativeMethods.WaitForMessage(0, 0, WaitMilliseconds, AllInput, InputAvailable);
            while (NativeMethods.PeekMessage(message, 0, 0, 0, RemoveMessage) != 0)
            {
                if (MemoryMarshal.Read<uint>(message[MessageNumberOffset..]) == QuitMessage)
                {
                    quit = true;
                    exitCode = MemoryMarshal.Read<nuint>(message[(MessageNumberOffset + sizeof(long))..]);
                    _ = NativeMethods.PostThreadMessage(job.ThreadId, QuitMessage, exitCode, 0);
                    continue;
                }

                _ = NativeMethods.TranslateMessage(message);
                _ = NativeMethods.DispatchMessage(message);
            }
        }

        if (quit)
        {
            NativeMethods.PostQuitMessage((int)exitCode);
        }
    }

    /// <summary>One piece of work and what came of it.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="work">The work.</param>
    /// <param name="callerThreadId">The Windows id of the thread that waits for the work.</param>
    private sealed class Job<T>(Func<T> work, uint callerThreadId)
    {
        /// <summary>The message that does nothing but wake a waiting thread.</summary>
        private const uint WakeMessage = 0x0000;

        /// <summary>The Windows id of the thread that runs the work, or 0 before it starts.</summary>
        private uint _threadId;

        /// <summary>Set once the result or the failure is in place.</summary>
        private volatile bool _ended;

        /// <summary>Gets the Windows id of the thread that runs the work.</summary>
        internal uint ThreadId => Volatile.Read(ref _threadId);

        /// <summary>Gets a value indicating whether the work has ended.</summary>
        internal bool Ended => _ended;

        /// <summary>Gets the result of work that succeeded.</summary>
        internal T? Result { get; private set; }

        /// <summary>Gets the failure of work that did not.</summary>
        internal ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Runs the work, keeps its result or its failure, and wakes the caller.</summary>
        internal void Run()
        {
            Volatile.Write(ref _threadId, NativeMethods.GetCurrentThreadId());
            try
            {
                Result = work();
            }
            catch (Exception ex)
            {
                // The caller's thread rethrows it.
                Failure = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                _ended = true;
                _ = NativeMethods.PostThreadMessage(callerThreadId, WakeMessage, 0, 0);
            }
        }
    }
}
