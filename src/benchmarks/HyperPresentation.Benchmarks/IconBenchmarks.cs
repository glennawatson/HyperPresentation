// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures baked icons on the CPU and Vulkan render backends: a steady frame of a bar of tool buttons that show
/// icons from a set against the same bar with built-in glyphs, the same bar in two colours, the cost of a screen opening and leaving, and
/// the first frame of a screen that has just opened. A backend the machine does not have measures nothing.
/// </summary>
public class IconBenchmarks
{
    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The bars drawn on the CPU backend.</summary>
    private IconRig _cpuRig = null!;

    /// <summary>The Vulkan backend, or <see langword="null"/> on a machine with no Vulkan driver.</summary>
    private VulkanRenderBackend? _gpu;

    /// <summary>The bars drawn on the Vulkan backend, or <see langword="null"/> on a machine with no Vulkan driver.</summary>
    private IconRig? _gpuRig;

    /// <summary>Creates the bars on each backend and warms the caches.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(IconRig.FrameWidth, IconRig.FrameHeight));
        _cpuRig = new(_cpu, BakeTarget.Cpu);
        SetupVulkan();
    }

    /// <summary>Releases the bars and the backends.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _cpuRig.Dispose();
        _gpuRig?.Dispose();
        _cpu.Dispose();
        _gpu?.Dispose();
    }

    /// <summary>Draws a frame that is only the background on the CPU, which is the cost the bar rows share and the icon rows are read against.</summary>
    [Benchmark(Baseline = true)]
    public void EmptyFrame() => _cpuRig.EmptyFrame();

    /// <summary>Draws the bar of glyph buttons on the CPU.</summary>
    [Benchmark]
    public void GlyphBarFrame() => _cpuRig.GlyphBarFrame();

    /// <summary>Draws the bar of buttons that show a baked icon on the CPU, from its cached surface.</summary>
    [Benchmark]
    public void IconBarFrame() => _cpuRig.IconBarFrame();

    /// <summary>Draws the same bar in the light palette and then in the dark one on the CPU, as a window does when its theme changes back and forth.</summary>
    [Benchmark]
    public void ColourChangeFrames() => _cpuRig.ColourChangeFrames();

    /// <summary>Opens a screen's lease on the set and leaves it again, which frees whatever the screen held.</summary>
    [Benchmark]
    public void OpenAndLeaveScreen() => _cpuRig.OpenAndLeaveScreen();

    /// <summary>Opens the screen, draws its first frame on the CPU with nothing cached, and leaves, which is what showing a screen for the first time costs.</summary>
    [Benchmark]
    public void OpenFirstFrameAndLeave() => _cpuRig.OpenFirstFrameAndLeave();

    /// <summary>Draws a frame that is only the background on the GPU and waits for it, which is the fixed cost of a frame.</summary>
    [Benchmark]
    public void VulkanEmptyFrame() => _gpuRig?.EmptyFrame();

    /// <summary>Draws the bar of glyph buttons on the GPU and waits for it.</summary>
    [Benchmark]
    public void VulkanGlyphBarFrame() => _gpuRig?.GlyphBarFrame();

    /// <summary>Draws the bar of buttons that show a baked icon on the GPU and waits for it, from its cached surface.</summary>
    [Benchmark]
    public void VulkanIconBarFrame() => _gpuRig?.IconBarFrame();

    /// <summary>Draws the same bar in the light palette and then in the dark one on the GPU.</summary>
    [Benchmark]
    public void VulkanColourChangeFrames() => _gpuRig?.ColourChangeFrames();

    /// <summary>Opens a screen's lease on the GPU's set and leaves it again, which frees the surfaces the screen held.</summary>
    [Benchmark]
    public void VulkanOpenAndLeaveScreen() => _gpuRig?.OpenAndLeaveScreen();

    /// <summary>Opens the screen, draws its first frame on the GPU with nothing cached, and leaves, which includes uploading the icon.</summary>
    [Benchmark]
    public void VulkanOpenFirstFrameAndLeave() => _gpuRig?.OpenFirstFrameAndLeave();

    /// <summary>Creates the Vulkan backend and its bars when the machine has a Vulkan driver.</summary>
    private void SetupVulkan()
    {
        var context = VulkanContext.TryCreate();
        if (context is null)
        {
            return;
        }

        _gpu = new(context);
        _gpu.Resize(new(IconRig.FrameWidth, IconRig.FrameHeight));
        _gpuRig = new(_gpu, BakeTarget.Vulkan);
    }
}
