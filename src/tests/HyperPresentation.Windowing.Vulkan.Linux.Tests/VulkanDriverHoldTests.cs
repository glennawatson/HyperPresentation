// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Vulkan.Tests;

/// <summary>Checks that the drivers stay loaded between contexts. A driver loaded again takes a thread key it never gives back.</summary>
[NotInParallel]
public sealed class VulkanDriverHoldTests
{
    /// <summary>The list of what the process has mapped.</summary>
    private const string Maps = "/proc/self/maps";

    /// <summary>Verifies that every driver library a context loaded is still loaded once the context is gone.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedContext_LeavesTheDriversLoaded(CancellationToken cancellationToken)
    {
        var context = VulkanContext.TryCreate();
        Skip.When(context is null, "This machine has no Vulkan driver.");
        var during = await DriversAsync(cancellationToken);
        context!.Dispose();

        var after = await DriversAsync(cancellationToken);

        await Assert.That(during.Except(after, StringComparer.Ordinal)).IsEmpty();
    }

    /// <summary>Lists the Vulkan driver libraries the process has loaded.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Their paths.</returns>
    private static async Task<string[]> DriversAsync(CancellationToken cancellationToken) =>
    [
        .. (await File.ReadAllLinesAsync(Maps, cancellationToken).ConfigureAwait(false))
            .Select(static line => line[(line.LastIndexOf(' ') + 1)..])
            .Where(static path => path.Contains("libvulkan_", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal),
    ];
}
