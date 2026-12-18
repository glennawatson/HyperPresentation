// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Lets one test at a time use the desktop clipboard. The clipboard belongs to the whole desktop, so the test runs of both target
/// frameworks, which run at the same moment on a build machine, would otherwise copy over each other and hold it open against each other.
/// A lock file in the temporary folder is the one thing both runs can see. The serial assembly keeps the tests of one run apart, but each
/// target framework is a separate process, so it does not make this lock unnecessary.
/// </summary>
internal static class ClipboardGate
{
    /// <summary>The name of the lock file.</summary>
    private const string LockName = "hyperpresentation-tests-clipboard.lock";

    /// <summary>How often a test that is waiting asks for the lock.</summary>
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(20);

    /// <summary>The longest a test waits before it gives up, which is far longer than any one clipboard test takes.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(2);

    /// <summary>Waits for the clipboard and takes it. Dispose the result to let the next test have it.</summary>
    /// <returns>The lock, held until it is disposed.</returns>
    internal static async Task<IDisposable> EnterAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), LockName);
        using var timeout = new CancellationTokenSource(Longest);
        using var timer = new PeriodicTimer(Poll);
        var held = TryTake(path);
        while (held is null)
        {
            _ = await timer.WaitForNextTickAsync(timeout.Token);
            held = TryTake(path);
        }

        return held;
    }

    /// <summary>Takes the lock when nobody else holds it.</summary>
    /// <param name="path">The lock file.</param>
    /// <returns>The held lock, or <see langword="null"/> when another test holds it.</returns>
    private static FileStream? TryTake(string path)
    {
        try
        {
            return new(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
