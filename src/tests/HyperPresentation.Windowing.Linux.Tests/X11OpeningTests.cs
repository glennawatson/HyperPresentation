// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Linux.X11;

namespace HyperPresentation.Windowing.Linux.Tests;

/// <summary>Checks that connecting to an X server gives up on one that does not answer.</summary>
[SupportedOSPlatform("linux")]
public sealed class X11OpeningTests
{
    /// <summary>The connection the stand-ins hand back.</summary>
    private const nint Connection = 42;

    /// <summary>The first TCP port of the X protocol: display N listens on this port plus N.</summary>
    private const int FirstDisplayPort = 6000;

    /// <summary>Long enough for anything that is going to happen.</summary>
    private static readonly TimeSpan Plenty = TimeSpan.FromSeconds(30);

    /// <summary>The limit given to a connection that will never arrive.</summary>
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);

    /// <summary>Verifies a connection that arrives in time is handed over and not closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_InTime_GivesTheConnection()
    {
        var closed = 0;

        var opened = X11Display.Open(static () => Connection, _ => closed++, Plenty);

        await Assert.That(opened).IsEqualTo(Connection);
        await Assert.That(closed).IsEqualTo(0);
    }

    /// <summary>Verifies a connection that arrives after the limit is given up on, and closed when it does arrive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_TooLate_GivesNothingAndClosesWhatArrives()
    {
        using var answer = new SemaphoreSlim(0);
        var closed = new TaskCompletionSource<nint>(TaskCreationOptions.RunContinuationsAsynchronously);

        var opened = X11Display.Open(() => answer.Wait(Plenty) ? Connection : 0, closed.SetResult, Short);
        _ = answer.Release();

        await Assert.That(opened).IsEqualTo((nint)0);
        await Assert.That(await closed.Task.WaitAsync(Plenty)).IsEqualTo(Connection);
    }

    /// <summary>Verifies a system with no X library says so to the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_WithoutTheLibrary_Throws()
    {
        await Assert.That(static () => X11Display.Open(static () => throw new DllNotFoundException(), static _ => { }, Plenty))
            .Throws<DllNotFoundException>();
        await Assert.That(static () => X11Display.Open(static () => throw new EntryPointNotFoundException(), static _ => { }, Plenty))
            .Throws<EntryPointNotFoundException>();
    }

    /// <summary>Verifies the real library gives up on a server that accepts the connection and never says anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OfAServerThatNeverAnswers_GivesUp()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var display = ((IPEndPoint)silent.LocalEndpoint).Port - FirstDisplayPort;

        var opened = X11Display.Open($"127.0.0.1:{display}");

        await Assert.That(opened).IsEqualTo((nint)0);
    }
}
