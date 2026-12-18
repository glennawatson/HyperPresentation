// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Copies again while other programs hold the clipboard. Programs on the desktop open it after each change, on a loaded machine for
/// longer than one copy or read waits.
/// </summary>
public static class ClipboardPatience
{
    /// <summary>The longest a copy is tried again.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(30);

    /// <summary>Repeats a copy and read until something is read, staying on the caller's thread, which owns the window.</summary>
    /// <typeparam name="T">What is read.</typeparam>
    /// <param name="copyAndRead">Copies, then reads; <see langword="null"/> when either was refused.</param>
    /// <returns>What was read, or <see langword="null"/> when the clipboard never came free.</returns>
    public static T? CopyAndRead<T>(Func<T?> copyAndRead)
        where T : class
    {
        T? read = null;
        _ = SpinWait.SpinUntil(() => (read = copyAndRead()) is not null, Longest);
        return read;
    }
}
