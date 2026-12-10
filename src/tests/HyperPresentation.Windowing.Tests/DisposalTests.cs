// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Keeps a resource that passes a check and disposes one that does not.</summary>
public sealed class DisposalTests
{
    /// <summary>Verifies a resource that passes the check is kept and left open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeepIf_Passing_KeepsTheResource()
    {
        var resource = new RecordingDisposable();

        var kept = Disposal.KeepIf(resource, static _ => true);

        await Assert.That(kept).IsSameReferenceAs(resource);
        await Assert.That(resource.IsDisposed).IsFalse();
    }

    /// <summary>Verifies a resource that fails the check is disposed and not kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeepIf_Failing_DisposesTheResource()
    {
        var resource = new RecordingDisposable();

        var kept = Disposal.KeepIf(resource, resource, static (_, state) => state.IsDisposed);

        await Assert.That(kept).IsNull();
        await Assert.That(resource.IsDisposed).IsTrue();
    }

    /// <summary>Verifies no resource gives none, without running the check.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeepIf_Nothing_GivesNothing()
    {
        var checks = 0;

        var kept = Disposal.KeepIf<RecordingDisposable>(
            null,
            _ =>
            {
                checks++;
                return true;
            });

        await Assert.That(kept).IsNull();
        await Assert.That(checks).IsEqualTo(0);
    }
}
