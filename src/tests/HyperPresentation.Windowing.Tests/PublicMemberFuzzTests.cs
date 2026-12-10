// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Calls every public static method of the windowing and CPU rendering libraries' helper classes, and every public member of their
/// values, with any arguments, and checks each one returns or refuses an argument outside its contract. It also checks every public
/// member and type of both is fuzzed, here or by the test each entry names.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Why the CPU pixel helpers are left to their own tests.</summary>
    private const string PixelSpanTest = "Takes pixels as spans, which reflection cannot pass; ";

    /// <summary>Why the shape painters are left to their own tests.</summary>
    private const string TargetTest = "Takes a RenderTarget, a ref struct that reflection cannot pass; ";

    /// <summary>Gets the windowing library and how to fuzz it.</summary>
    private static PublicApiSetup Windowing { get; } = new(
        typeof(WindowEvent).Assembly,
        [typeof(WindowEvent).Assembly, typeof(LayoutRect).Assembly],
        Values,
        static _ => false,
        [],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["RenderTargetShapes.Clear"] = $"{TargetTest}RenderTargetShapesFuzzTests clears targets of any size and padding.",
            ["RenderTargetShapes.Fill"] = $"{TargetTest}RenderTargetShapesFuzzTests fills any rectangle into any target against a per-pixel model.",
            ["RenderTargetShapes.LayoutOf"] = $"{TargetTest}RenderTargetShapesFuzzTests checks the layout of targets of any size and padding.",
            ["RenderBackendSelector.Choose"] = "Generic over the state its factories take; RenderBackendSelectorTests and RenderBackendSelectorFallbackTests cover every fallback.",
            ["DisposeOnFailure.Make"] = "Generic over what it owns and makes; DisposeOnFailureTests checks any value and any failing step against a model.",
            ["DisposeOnFailure.Run"] = "Generic over what it owns; DisposeOnFailureTests checks any succeeding or failing step against a model.",
        },
        new Dictionary<Type, string>
        {
            [typeof(BackendChoice)] = "The data RenderBackendSelector returns, with no code of its own; RenderBackendSelectorTests checks every choice it holds.",
            [typeof(AccessibleWindow)] = "Opens a native window and its screen reader bridge; AccessibleWindowTests covers it, and the platform tests drive real windows.",
            [typeof(QuadBatcher<>)] = "Generic over its tile type; QuadBatcherFuzzTests checks any run of clips, opacities, clears and quads against a model.",
            [typeof(QuadBatch<>)] = "One run of a QuadBatcher; QuadBatcherFuzzTests checks every run against a model.",
        },
        static () => new PlainScope());

    /// <summary>Gets the CPU rendering library and how to fuzz it.</summary>
    private static PublicApiSetup Cpu { get; } = new(
        typeof(CpuFill).Assembly,
        [typeof(CpuFill).Assembly, typeof(WindowEvent).Assembly, typeof(LayoutRect).Assembly],
        static (_, _) => null,
        static _ => false,
        [],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CpuBlend.IsOpaque"] = $"{PixelSpanTest}CpuBlendFuzzTests checks every path of it against the scalar loop.",
            ["CpuBlend.MixRows"] = $"{PixelSpanTest}CpuBlendFuzzTests checks every path of it against the scalar loop.",
            ["CpuBlit.Draw"] = $"{PixelSpanTest}CpuBlitFuzzTests copies, stretches and blends any tile into any target against a plain model.",
            ["CpuFill.Fill"] = $"{PixelSpanTest}CpuFillFuzzTests checks it over any row against a plain fill.",
            ["CpuFill.Over"] = $"{PixelSpanTest}CpuFillFuzzTests checks it over any row against plain source over.",
        },
        new Dictionary<Type, string>
        {
            [typeof(CpuPixelSurface)] = "Owns pixel memory; CpuRenderBackendFuzzTests makes, writes and draws surfaces of any size through the backend.",
            [typeof(CpuRenderBackend)] = "Owns its frame's pixels; CpuRenderBackendFuzzTests resizes and draws any frames through it against a model.",
        },
        static () => new PlainScope());

    /// <summary>Gets what the windowing library offers to fuzz.</summary>
    private static PublicApiCatalogue WindowingCatalogue { get; } = PublicApiFuzz.Catalogue(Windowing);

    /// <summary>Gets what the CPU rendering library offers to fuzz.</summary>
    private static PublicApiCatalogue CpuCatalogue { get; } = PublicApiFuzz.Catalogue(Cpu);

    /// <summary>Verifies that any windowing member called with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyWindowingCall_ReturnsOrRefuses() => await Assert.That(PublicApiFuzz.SampleCalls(Windowing, WindowingCatalogue)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that any CPU rendering member called with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyCpuCall_ReturnsOrRefuses() => await Assert.That(PublicApiFuzz.SampleCalls(Cpu, CpuCatalogue)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that every member and type of both libraries is fuzzed here or by a test its entry names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            foreach (var (setup, catalogue) in new[] { (Windowing, WindowingCatalogue), (Cpu, CpuCatalogue) })
            {
                await Assert.That(PublicApiFuzz.Unfuzzed(setup, catalogue)).IsEmpty();
                await Assert.That(PublicApiFuzz.Stale(setup, catalogue)).IsEmpty();
                await Assert.That(PublicApiFuzz.UnfuzzedTypes(setup, catalogue)).IsEmpty();
                await Assert.That(PublicApiFuzz.StaleTypes(setup, catalogue)).IsEmpty();
            }
        }
    }

    /// <summary>Gets this library's own values for a type: an accessibility tree to walk, a menu action or a list of menu items.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> to fall back to the plain values and the type's constructor.</returns>
    private static Gen<object?>? Values(Type type, int depth) => type switch
    {
        _ when type == typeof(IAccessibleTree) => FuzzValues.OrNull(Gen.Const(static () => new FakeAccessibleTree())),
        _ when type == typeof(Action) => FuzzValues.OrNull(Gen.Const((Action)Nothing)),
        _ when type == typeof(NativeMenuItem[]) => FuzzValues.OrNull(Gen.Int[0, depth].Select(static count => Enumerable.Repeat(NativeMenuItem.Separator, count).ToArray())),
        _ => null,
    };

    /// <summary>Does nothing, as the action of a generated menu item.</summary>
    private static void Nothing()
    {
        // A menu item's action only runs when a native menu is chosen, which no fuzzed call does.
    }
}
