// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Platform.Linux.X11;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that an X connection is closed when its window lets go of it, and not when the handle is merely finalized.</summary>
public sealed class X11DisplayHandleTests
{
    /// <summary>The longest the test waits for the server to start, in seconds.</summary>
    private const double StartSeconds = 30;

    /// <summary>Verifies a handle that is disposed, as a finalizer would, keeps the connection open until the window lets go of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_BeforeTheWindowLetsGo_KeepsTheConnectionOpen()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(StartSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token).ConfigureAwait(false) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return;
        }

        var handle = new X11DisplayHandle(X11Display.Open(name));
        var link = ConnectionLink(handle);
        var target = link.LinkTarget;

        handle.Dispose();
        var openAfterDispose = new FileInfo(link.FullName).LinkTarget == target;
        handle.LetGo();
        var openAfterLetGo = new FileInfo(link.FullName).LinkTarget == target;

        await Assert.That(target).IsNotNull();
        await Assert.That(openAfterDispose).IsTrue();
        await Assert.That(openAfterLetGo).IsFalse();
        await Assert.That(handle.IsClosed).IsTrue();
    }

    /// <summary>Gets the entry that stands for the connection's socket among the descriptors of the process.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The entry.</returns>
    private static FileInfo ConnectionLink(X11DisplayHandle handle) =>
        new(string.Create(CultureInfo.InvariantCulture, $"/proc/self/fd/{LinuxNative.XConnectionNumber(handle.Value)}"));
}
