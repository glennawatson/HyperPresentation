// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures one Vulkan command called two ways: through a function pointer that <c>vkGetDeviceProcAddr</c> gave, which goes straight to
/// the driver, and through a source generated import of the loader's own export, which the loader's trampoline forwards to the driver.
/// <c>vkGetDeviceQueue</c> shows the call alone, and <c>vkCmdSetScissor</c> in a batch shows a command recorded into a real command buffer.
/// </summary>
public unsafe partial class VulkanCallBenchmarks
{
    /// <summary>The number of scissor commands recorded in one batch.</summary>
    private const int ScissorBatch = 4096;

    /// <summary>The Vulkan loader on Linux.</summary>
    private const string Loader = "libvulkan.so.1";

    /// <summary>The recorded scissor: 64 by 64 at the origin, a VkRect2D.</summary>
    private static readonly Rect Scissor = new(0, 0, 64, 64);

    /// <summary>The context, or <see langword="null"/> on a machine with no Vulkan driver.</summary>
    private VulkanContext? _context;

    /// <summary>The frame commands whose buffer the scissors are recorded in.</summary>
    private VulkanFrameCommands? _commands;

    /// <summary>The address of the device's <c>vkGetDeviceQueue</c>.</summary>
    private nint _getDeviceQueue;

    /// <summary>The address of the device's <c>vkCmdSetScissor</c>.</summary>
    private nint _setScissor;

    /// <summary>Finds the functions and starts a command buffer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _context = VulkanContext.TryCreate();
        if (_context is null)
        {
            return;
        }

        _getDeviceQueue = NativeMethods.GetDeviceProcAddr(_context.Device, "vkGetDeviceQueue\0"u8);
        _setScissor = NativeMethods.GetDeviceProcAddr(_context.Device, "vkCmdSetScissor\0"u8);
        _commands = new(_context);
        _ = _commands.Begin();
    }

    /// <summary>Destroys the objects.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _commands?.Dispose();
        _context?.Dispose();
    }

    /// <summary>Gets the device queue through a function pointer from <c>vkGetDeviceProcAddr</c>.</summary>
    /// <returns>The queue.</returns>
    [Benchmark(Baseline = true)]
    public nint DeviceQueueFunctionPointer()
    {
        if (_context is null)
        {
            return 0;
        }

        nint queue = 0;
        ((delegate* unmanaged<nint, uint, uint, nint*, void>)_getDeviceQueue)(_context.Device, _context.QueueFamily, 0, &queue);
        return queue;
    }

    /// <summary>Gets the device queue through a source generated import of the loader's trampoline.</summary>
    /// <returns>The queue.</returns>
    [Benchmark]
    public nint DeviceQueueLibraryImport()
    {
        if (_context is null)
        {
            return 0;
        }

        NativeLoader.GetDeviceQueue(_context.Device, _context.QueueFamily, 0, out var queue);
        return queue;
    }

    /// <summary>Records a batch of scissors through function pointers from <c>vkGetDeviceProcAddr</c>.</summary>
    [Benchmark(OperationsPerInvoke = ScissorBatch)]
    public void ScissorsFunctionPointer()
    {
        // Begin resets the pool, so the buffer holds one batch and not every batch so far.
        if (_commands is null || !_commands.Begin())
        {
            return;
        }

        var commandBuffer = _commands.Buffer.Handle.Value;
        var function = (delegate* unmanaged<nint, uint, uint, in Rect, void>)_setScissor;
        for (var i = 0; i < ScissorBatch; i++)
        {
            function(commandBuffer, 0, 1, in Scissor);
        }
    }

    /// <summary>Records a batch of scissors through source generated imports of the loader's trampoline.</summary>
    [Benchmark(OperationsPerInvoke = ScissorBatch)]
    public void ScissorsLibraryImport()
    {
        if (_commands is null || !_commands.Begin())
        {
            return;
        }

        var commandBuffer = _commands.Buffer.Handle.Value;
        for (var i = 0; i < ScissorBatch; i++)
        {
            NativeLoader.SetScissor(commandBuffer, 0, 1, in Scissor);
        }
    }

    /// <summary>A VkRect2D.</summary>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Rect(int X, int Y, uint Width, uint Height);

    /// <summary>The loader's exports the benchmarks call.</summary>
    private static partial class NativeLoader
    {
        /// <summary>Native <c>vkGetDeviceQueue</c>.</summary>
        /// <param name="device">The device.</param>
        /// <param name="family">The queue family.</param>
        /// <param name="index">The queue index.</param>
        /// <param name="queue">Receives the queue.</param>
        [LibraryImport(Loader, EntryPoint = "vkGetDeviceQueue")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void GetDeviceQueue(nint device, uint family, uint index, out nint queue);

        /// <summary>Native <c>vkCmdSetScissor</c>.</summary>
        /// <param name="commandBuffer">The command buffer.</param>
        /// <param name="first">The first scissor.</param>
        /// <param name="count">The number of scissors.</param>
        /// <param name="scissors">The scissors.</param>
        [LibraryImport(Loader, EntryPoint = "vkCmdSetScissor")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void SetScissor(nint commandBuffer, uint first, uint count, in Rect scissors);
    }
}
