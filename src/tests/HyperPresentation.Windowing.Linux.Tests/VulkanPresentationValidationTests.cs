// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Runs the presentation tests again under the Vulkan validation layer and fails on anything it reports. The layer is picked up when a
/// process starts, so the tests run in a child process. The test skips where the layer is not installed.
/// </summary>
public sealed class VulkanPresentationValidationTests
{
    /// <summary>The tests the child process runs: every way a frame reaches a window.</summary>
    private const string PresentationTests =
        "/*/*/(VulkanSwapchainTests)|(VulkanRenderBackendPresentationTests)|(VulkanDmabufChainTests)/*";

    /// <summary>The validation layer's name.</summary>
    private const string ValidationLayer = "VK_LAYER_KHRONOS_validation";

    /// <summary>The words the layer starts each error it reports with.</summary>
    private const string ReportedError = "Validation Error";

    /// <summary>What the loader says, when asked to, as it puts the layer into an instance.</summary>
    private const string LayerLoaded = $"Insert instance layer \"{ValidationLayer}\"";

    /// <summary>What the test runner writes when every test passed or skipped.</summary>
    private const string AllPassed = "Test run summary: Passed";

    /// <summary>Verifies that presenting through a swapchain and through dmabufs is valid use of Vulkan.</summary>
    /// <param name="cancellationToken">Stops the child process.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task Presentation_ReportsNoValidationErrors(CancellationToken cancellationToken)
    {
        var output = await RunAsync(cancellationToken);
        if (!output.Contains(LayerLoaded, StringComparison.Ordinal))
        {
            Skip.Test("This machine has no Vulkan driver or no Vulkan validation layer.");
        }

        var errors = string.Join('\n', output.Split('\n').Where(static line => line.Contains(ReportedError, StringComparison.Ordinal)).Distinct());

        await Assert.That(errors).IsEmpty();
        await Assert.That(output).Contains(AllPassed);
    }

    /// <summary>Runs this assembly's presentation tests in a process of their own with the validation layer on.</summary>
    /// <param name="cancellationToken">Stops the process.</param>
    /// <returns>Everything the process and the layer wrote.</returns>
    private static async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var host = Environment.ProcessPath!;
        var start = new ProcessStartInfo(host) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(host) == "dotnet")
        {
            start.ArgumentList.Add(typeof(VulkanPresentationValidationTests).Assembly.Location);
        }

        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add(PresentationTests);
        start.Environment["VK_INSTANCE_LAYERS"] = ValidationLayer;
        start.Environment["VK_LOADER_DEBUG"] = "layer";

        using var child = Process.Start(start)!;
        try
        {
            var output = child.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = child.StandardError.ReadToEndAsync(cancellationToken);
            await child.WaitForExitAsync(cancellationToken);
            return await output + await error;
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
        }
    }
}
