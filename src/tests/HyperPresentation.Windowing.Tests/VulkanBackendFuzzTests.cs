// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using VkResults = HyperPresentation.Rendering.Vulkan.Interop.VkResults;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Uses a Vulkan backend and its dmabuf chain in any order, with windows that take or refuse frames and GPU steps that refuse,
/// and gives the result checks any answers.
/// </summary>
[NotInParallel]
public sealed class VulkanBackendFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 8;

    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 48;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>The frames a dmabuf chain offers.</summary>
    private const int Frames = 3;

    /// <summary>The bytes of a GPU's memory properties.</summary>
    private const int MemoryBytes = 4 + (32 * 8);

    /// <summary>The bits of a colour's alpha channel.</summary>
    private const uint OpaqueAlpha = 0xFF000000;

    /// <summary>The names of the steps a GPU can refuse.</summary>
    private static readonly RefusedStep[] Refusals = [RefusedStep.CreateImage, RefusedStep.Allocate, RefusedStep.BindImageMemory, RefusedStep.GetMemoryFd];

    /// <summary>Gets one step: what happens, a size and a choice.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Int[0, Kinds - 1],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[1, MostSide]), (FuzzCounts.Rare, Gen.Const(0))),
        Gen.Int[-1, Frames],
        static (kind, side, choice) => new Step(kind, side, choice));

    /// <summary>Verifies any use of a backend, shown in a window that takes or refuses its frames, is answered or refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUseOfABackend_IsAnsweredOrRefused()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, "There is no GPU.");
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Bool).Sample(
            (steps, takes) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                VulkanRenderBackend backend = new(VulkanContext.TryCreate()!);
                var used = Run(backend, new(takes), steps);
                backend.Dispose();
                backend.Dispose();
                return used && !backend.IsAlive;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that after any resize of a backend that drew a fading layer, a fading layer of the new size draws as the CPU
    /// backend draws it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResizeAfterAFadingLayer_DrawsAsTheCpuDoes()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, "There is no GPU.");
        var checkedCases = 0;
        var side = Gen.Int[1, MostSide];
        Gen.Select(side, side, Gen.Double[0, 1], Gen.UInt).Sample(
            (width, height, opacity, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var gpu = new VulkanRenderBackend(VulkanContext.TryCreate()!);
                using var cpu = new CpuRenderBackend(static (_, _, _) => { });
                gpu.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
                BackendParityFrame.DrawLayers(gpu);
                gpu.Resize(new(width, height));
                cpu.Resize(new(width, height));
                Fade(gpu, width, height, opacity, color);
                Fade(cpu, width, height, opacity, color);
                var drawn = new byte[width * height * BackendParityFrame.BytesPerPixel];
                gpu.ReadPixels(drawn);
                return BackendParityFrame.MaxDifference(cpu.FramePixels, drawn) <= BackendParityFrame.Tolerance;
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies a chain whose GPU refuses a step is left unusable, and any use of it after does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRefusedStep_LeavesAChainUnusable()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is not { CanExportDmabuf: true }, "This GPU cannot share frames as dmabufs.");
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Refusals), Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (refused, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var context = VulkanContext.TryCreate()!;
                FuzzWindow window = new(true);
                using var backend = new VulkanRenderBackend(context);
                backend.Resize(new(width, height));
                VulkanDmabufChain chain = new(context, window, DmabufStandIns.Refusing(context, refused));
                var adopted = backend.Adopt(chain);
                var shares = VulkanDmabufChain.Shares(context, DmabufStandIns.Refusing(context, refused));
                using var pipelines = new VulkanPipelines(context);
                using var frame = new VulkanFrameTarget(context, pipelines.RenderPass, width, height);
                using var unusable = new VulkanDmabufChain(context, window, DmabufStandIns.Refusing(context, refused));
                unusable.RecordCopy(0, frame);
                unusable.Present();
                using var sized = VulkanDmabufChain.TryCreate(context, window, canExport: true)!;
                sized.RecordCopy(0, frame);
                sized.Resize(width + 1, height);
                sized.RecordCopy(0, frame);
                sized.Present();
                shares |= VulkanDmabufChain.SharesWhenOffered(context, offered: false) || VulkanDmabufChain.SharesThrough(context, 0);
                return !adopted && !shares && VulkanDmabufChain.Shares(context) && VulkanDmabufChain.WithGetMemoryFd(context, window, 0) is null
                    && !backend.Adopt(VulkanDmabufChain.TryCreate(context, window, canExport: false));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any result code, loader and memory table is checked, or fails the way it is documented to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAnswer_IsCheckedOrReported()
    {
        var checkedCases = 0;
        var result = Gen.Frequency((FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Common, Gen.Int));
        var address = Gen.Frequency((FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Common, Gen.Int[1, MostSide]));
        Gen.Select(result, address, address, Gen.Byte.Array[MemoryBytes], Gen.UInt, Gen.UInt[0, Frames]).Sample(
            (code, function, loader, memory, types, wanted) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var succeeded = code == 0;
                using var owned = new MemoryStream();
                var reported = Checked(() => VkResults.Made(code, 1, "made")) == succeeded
                    && Checked(() => VkResults.MadeOrUnsupported(code, 1, "supported")) == succeeded
                    && Checked(() => VkResults.MadeOrDispose(code, 1, owned, "owned")) == succeeded
                    && Checked(() =>
                    {
                        VkResults.Check(code, "checked");
                        return 0;
                    }) == succeeded
                    && (VkResults.MadeOrNone(code, 1) == 1) == succeeded
                    && Checked(() => VulkanNative.Require(function, loader)) == (function != 0)
                    && owned.CanRead == succeeded;
                return reported
                    && Fits(memory, types, wanted)
                    && VulkanContext.IsReasonToUseTheCpu(new DllNotFoundException()) && !VulkanContext.IsReasonToUseTheCpu(new InvalidDataException())
                    && Checked(() => VulkanContext.DestroyInstanceOnFailure(0, code, static (_, state) => state == 0 ? state : throw new PlatformNotSupportedException())) == succeeded;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Draws a fill that fades as a layer over a white frame.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="width">The frame's width.</param>
    /// <param name="height">The frame's height.</param>
    /// <param name="opacity">How far the layer is faded.</param>
    /// <param name="color">The fill's colour, drawn opaque.</param>
    private static void Fade(IRenderBackend backend, int width, int height, double opacity, uint color)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(uint.MaxValue);
        pass.SetOpacity(opacity);
        pass.FillRect(new(0, 0, width, height), color | OpaqueAlpha);
        pass.SetOpacity(1);
    }

    /// <summary>Finds a memory type, or learns there is none.</summary>
    /// <param name="memory">The memory properties.</param>
    /// <param name="types">The types allowed.</param>
    /// <param name="wanted">The properties wanted.</param>
    /// <returns><see langword="true"/> when a found type is one of those allowed.</returns>
    private static bool Fits(byte[] memory, uint types, uint wanted)
    {
        try
        {
            return (types & (1U << VulkanMemory.FindType(memory, types, wanted))) != 0;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Makes a call that may fail as a loader, driver or GPU failure does.</summary>
    /// <typeparam name="T">The type the call gives.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it gave a value.</returns>
    private static bool Checked<T>(Func<T> call)
    {
        try
        {
            _ = call();
            return true;
        }
        catch (Exception error) when (error is InvalidOperationException or PlatformNotSupportedException or DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Runs steps against a backend.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="window">The window it may be shown in.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every step was answered as documented.</returns>
    private static bool Run(VulkanRenderBackend backend, FuzzWindow window, Step[] steps)
    {
        using var other = new CpuRenderBackend(static (_, _, _) => { });
        var answered = backend.Kind == RenderBackendKind.Vulkan && backend.DeviceName.Length > 0 && backend.KeptFrames == 0;
        using var tile = backend.Surfaces.Create(MostSide, MostSide);
        foreach (var step in steps)
        {
            switch (step.Kind)
            {
                case 0:
                {
                    backend.Resize(new(step.Side, step.Side));
                    break;
                }

                case 1:
                {
                    answered &= !backend.TryPresentToDmabufWindow(window) || backend.CanExportDmabuf;
                    break;
                }

                case 1 + 1 when !OperatingSystem.IsWindows():
                {
                    var presented = false;
                    _ = Checked(() => presented = backend.TryPresentToWin32Window(0, step.Choice));
                    answered &= !presented;
                    break;
                }

                case 1 + 1 + 1:
                {
                    answered &= !backend.Size.IsEmpty || !Checked(() =>
                    {
                        backend.ReadPixels([]);
                        return true;
                    });
                    using var foreign = other.Surfaces.Create(1, 1);
                    using var pass = backend.BeginFrame();
                    answered &= pass.Size == backend.Size && tile.ByteSize >= 0 && Refuses(pass, foreign);
                    break;
                }

                default:
                {
                    using var pass = backend.BeginFrame();
                    pass.Clear(0xFF101010);
                    pass.FillRect(new(0, 0, step.Side, step.Side), 0x80FF0000);
                    pass.DrawSurface(tile, new(0, 0, step.Side, step.Side), step.Choice > 0);
                    break;
                }
            }
        }

        return answered;
    }

    /// <summary>Draws a surface of another backend.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="foreign">The surface.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool Refuses(IFramePass pass, IRenderSurface foreign)
    {
        try
        {
            pass.DrawSurface(foreign, new(0, 0, 1, 1), false);
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>A window that takes its frames or refuses them, and gives back any frame.</summary>
    /// <param name="takes">Whether it takes them.</param>
    private sealed class FuzzWindow(bool takes) : IDmabufWindow
    {
        /// <summary>How often a frame was asked for.</summary>
        private int _asked;

        /// <inheritdoc/>
        public bool SetFrames(ReadOnlySpan<DmabufFrame> frames)
        {
            VulkanDmabufChain.CloseAll(frames);
            return takes;
        }

        /// <inheritdoc/>
        public int TakeFreeFrame()
        {
            _asked++;
            return (_asked % (Frames + 1)) - 1;
        }

        /// <inheritdoc/>
        public void ShowFrame(int index) => _asked += index & 1;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Side">A side.</param>
    /// <param name="Choice">A choice.</param>
    private sealed record Step(int Kind, int Side, int Choice);
}
