// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Tests the paths a runner cannot reach through Windows, with stand-ins for the system calls.</summary>
public sealed class Win32StandInTests
{
    /// <summary>A window the stand-ins answer for.</summary>
    private const nint Window = 1;

    /// <summary>The input context the stand-ins give.</summary>
    private const nint Context = 2;

    /// <summary>The part of the composition asked for.</summary>
    private const uint Part = 8;

    /// <summary>The text the stand-in composition holds.</summary>
    private const string Text = "ka";

    /// <summary>Verifies each preference tries its own backend first and then the others in turn.</summary>
    /// <param name="preference">The preference.</param>
    /// <param name="order">The backends in the order tried.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Direct3D11, "123")]
    [Arguments(RenderBackendPreference.Gpu, "123")]
    [Arguments(RenderBackendPreference.Direct3D12, "213")]
    [Arguments(RenderBackendPreference.Vulkan, "312")]
    public async Task InOrder_TriesEachUntilOneStarts(RenderBackendPreference preference, string order)
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        for (var starting = 0; starting <= order.Length; starting++)
        {
            var tried = new List<char>();
            var wanted = starting < order.Length ? order[starting] : '0';
            Func<nint, IRenderBackend?> Make(char name) => _ =>
            {
                tried.Add(name);
                return name == wanted ? backend : null;
            };

            var started = Win32GpuBackends.InOrder(preference, Window, Make('1'), Make('2'), Make('3'));

            await Assert.That(started is not null).IsEqualTo(starting < order.Length);
            await Assert.That(string.Concat(tried)).IsEqualTo(order[..Math.Min(starting + 1, order.Length)]);
        }
    }

    /// <summary>Verifies a failure that means there is no device gives nothing, and any other is thrown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OrNone_OnlyForAMissingDevice()
    {
        var made = Win32GpuBackends.OrNone(Window, static _ => Text, Win32GpuBackends.MeansNoDevice);
        var none = Win32GpuBackends.OrNone<string>(Window, static _ => throw new InvalidOperationException("No device."), Win32GpuBackends.MeansNoDevice);

        await Assert.That(made).IsEqualTo(Text);
        await Assert.That(none).IsNull();
        await Assert.That(static () => Win32GpuBackends.OrNone<string>(Window, static _ => throw new ArgumentException("Bad."), Win32GpuBackends.MeansNoDevice))
            .Throws<ArgumentException>();
    }

    /// <summary>Verifies the composition's text and cursor are read through the context, which is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Composition_IsReadAndReleased()
    {
        var released = 0;
        var calls = Calls(Context, Text.Length * sizeof(char), () => released++);

        var text = Win32InputMethod.ReadString(Window, Part, calls);
        var cursor = Win32InputMethod.ReadCursor(Window, calls);

        await Assert.That(text).IsEqualTo(Text);
        await Assert.That(cursor).IsEqualTo(Text.Length * sizeof(char));
        await Assert.That(released).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies nothing is read without a context, or when the composition has nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Composition_WithoutAContextOrText_ReadsNothing()
    {
        var released = 0;
        var missing = Calls(0, 0, () => released++);
        var empty = Calls(Context, 0, () => released++);

        await Assert.That(Win32InputMethod.ReadString(Window, Part, missing)).IsNull();
        await Assert.That(Win32InputMethod.ReadCursor(Window, missing)).IsEqualTo(-1);
        await Assert.That(Win32InputMethod.ReadString(Window, Part, empty)).IsNull();
        await Assert.That(released).IsEqualTo(1);
    }

    /// <summary>Verifies the names with no characters are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Named_LeavesOutEmptyNames()
    {
        await Assert.That(Win32Drops.Named([Text, string.Empty, Text])).IsEquivalentTo([Text, Text]);
        await Assert.That(Win32Drops.Named([string.Empty])).IsEmpty();
    }

    /// <summary>Makes stand-in input context calls over a composition holding <see cref="Text"/>.</summary>
    /// <param name="context">The context to give.</param>
    /// <param name="size">The bytes the composition reports.</param>
    /// <param name="released">Counts the releases.</param>
    /// <returns>The calls.</returns>
    private static Win32CompositionCalls Calls(nint context, int size, Action released) => new(
        _ => context,
        (_, _, buffer, _) =>
        {
            if (!buffer.IsEmpty)
            {
                MemoryMarshal.AsBytes(Text.AsSpan()).CopyTo(buffer);
            }

            return size;
        },
        (_, _) =>
        {
            released();
            return 1;
        });
}
