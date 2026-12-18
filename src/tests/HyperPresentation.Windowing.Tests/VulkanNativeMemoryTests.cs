// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the views of native memory and the function that is not available, which need no GPU.</summary>
public sealed class VulkanNativeMemoryTests
{
    /// <summary>The most bytes the tests map.</summary>
    private const int MostBytes = 256;

    /// <summary>A byte the first test writes through the view.</summary>
    private const byte Written = 0x5A;

    /// <summary>Verifies the bytes at an address are the bytes of the memory there, and writes through the view reach the memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MappedBytes_ViewTheMemoryAtAnAddress()
    {
        var memory = GC.AllocateArray<byte>(MostBytes, pinned: true);
        memory[0] = 1;
        memory[MostBytes - 1] = byte.MaxValue;
        var address = PinnedAddresses.OfFirstByte(memory);

        var view = VulkanNative.MappedBytes(address, MostBytes);
        view[1] = Written;
        var length = view.Length;
        var first = view[0];
        var last = view[MostBytes - 1];

        await Assert.That(length).IsEqualTo(MostBytes);
        await Assert.That(first).IsEqualTo((byte)1);
        await Assert.That(last).IsEqualTo(byte.MaxValue);
        await Assert.That(memory[1]).IsEqualTo(Written);
    }

    /// <summary>Verifies a view of any length over any bytes shows exactly those bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_AreShownByTheirView()
    {
        var checkedCases = 0;
        Gen.Byte.Array[1, MostBytes].Sample(
            bytes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var memory = GC.AllocateArray<byte>(bytes.Length, pinned: true);
                bytes.CopyTo(memory, 0);
                return VulkanNative.MappedBytes(PinnedAddresses.OfFirstByte(memory), bytes.Length).SequenceEqual(bytes);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a function the driver did not give is not available, and calling it fails before it touches anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingMemoryFdFunction_IsNotAvailableAndRefusesToBeCalled()
    {
        var missing = default(VulkanMemoryFdFunction);

        await Assert.That(missing.IsAvailable).IsFalse();
        await Assert.That(() => CallMissing(missing)).Throws<PlatformNotSupportedException>();
        await Assert.That(static () => VulkanMemoryFdFunction.Find(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Calls a function that is not available.</summary>
    /// <param name="function">The function.</param>
    /// <returns>The VkResult, which it never gives.</returns>
    private static int CallMissing(VulkanMemoryFdFunction function) => function.Call(default, default, out _);
}
