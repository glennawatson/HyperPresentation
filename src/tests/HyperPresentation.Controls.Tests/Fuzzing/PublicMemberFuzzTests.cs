// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Calls every public static method of the library's helper classes, the painters, colour helpers, tile and tab helpers, and every
/// public member of the values that can be built from their constructors, with any arguments, drawing into a real CPU frame, and
/// checks each one returns or refuses an argument outside its contract. It also checks every public member and type is fuzzed.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Why the image members are left to their own test.</summary>
    private const string ImagePixelsTest =
        "Takes a cancellation token, and some a file path that random text would write files at; "
        + "ImagePixelsFuzzTests fuzzes each with encoded, damaged and random images in a folder of its own.";

    /// <summary>Why the hosting types are left to the element test.</summary>
    private const string HostTest =
        "Hosts elements for a window; ElementFuzzTests attaches every element to a UiWindow, sends it any input through its ElementHost, "
        + "and asks its ElementAccessibility tree what a screen reader would.";

    /// <summary>Why the rendering types are left to the sheet view test.</summary>
    private const string SheetViewTest =
        "Renders sheets on worker threads, made and fed by a sheet view; SheetViewFuzzTests drives a view of real documents through a real renderer "
        + "with any input, and checks no render thread fails.";

    /// <summary>Why the binding runtime is left to its own test.</summary>
    private const string BindingTest =
        "Generic over view models, or linked to element trees and the window thread; BindingFuzzTests checks each against a plain model "
        + "and LibraryBindingTests drives the code a layout generates through it.";

    /// <summary>Why the layout members are left to their own test.</summary>
    private const string SheetLayoutTest = "Takes a sheet source; SheetLayoutFuzzTests lays out sheets of any sizes and arrangements through it and checks the result.";

    /// <summary>The largest side of a surface made for a call.</summary>
    private const int SurfaceSide = 64;

    /// <summary>An argument the frame of each call supplies.</summary>
    private enum FrameArgument
    {
        /// <summary>The frame's pass.</summary>
        Pass = 0,

        /// <summary>The frame's shape cache.</summary>
        Shapes = 1,
    }

    /// <summary>Gets the library and how to fuzz it.</summary>
    private static PublicApiSetup Setup { get; } = new(
        typeof(IElement).Assembly,
        [typeof(IElement).Assembly, typeof(Text.TextStyle).Assembly],
        Values,
        static type => type.IsAssignableTo(typeof(IElement)),
        ElementSupplied,
        Explained,
        FuzzedElsewhere,
        static () => new FrameScope());

    /// <summary>
    /// Gets the parameter types only an element tree supplies. A method that takes one is a step of an element's own work, so
    /// <see cref="ElementFuzzTests"/> fuzzes it through the elements that call it, with real trees, hosts and input.
    /// </summary>
    private static Type[] ElementSupplied => [typeof(IElement), typeof(ElementHost), typeof(UiWindow), typeof(MessageRequest), typeof(ITextClipboard)];

    /// <summary>Gets the members left to their own tests, each with the test that fuzzes it instead.</summary>
    private static Dictionary<string, string> Explained => new(StringComparer.Ordinal)
        {
            ["BindingPaths.Then"] = BindingTest,
            ["BindingPaths.WriteBack"] = BindingTest,
            ["PropertyChanges.Observe"] = BindingTest,
            ["WindowTitles.Follow"] = BindingTest,
            ["TranslatedTexts.Follow"] = "Takes the app's translation, which reflection cannot make; TranslatedTextsTests follows any texts through any changes of language.",
            ["InteractionPaths.Follow"] = "Generic over interactions; InteractionPathFuzzTests checks the handler stays on the latest interaction through any changes of the path.",
            ["CalendarPainter.DrawHeading"] =
                "Takes a span of day initials, which reflection cannot pass; ElementFuzzTests reaches it through Calendar and DatePicker, which draw headings with it.",
            ["CancellationExtensions.ThrowWhenCancelled"] = "Generic over a signal; CancellationExtensionsFuzzTests checks it against a model.",
            ["ImagePixels.Decode"] = ImagePixelsTest,
            ["ImagePixels.DecodeFrame"] = ImagePixelsTest,
            ["ImagePixels.FromDecoded"] = ImagePixelsTest,
            ["ImagePixels.LoadAsync"] = ImagePixelsTest,
            ["ImagePixels.LoadSvgAsync"] = ImagePixelsTest,
            ["ImagePixels.RenderSvg"] = ImagePixelsTest,
            ["ImagePixels.SaveAsync"] = ImagePixelsTest,
            ["KdeColorScheme.Read"] = "Takes a span, which reflection cannot pass; KdeColorSchemeFuzzTests fuzzes it with any bytes.",
            ["SheetLayout.Arrange"] = SheetLayoutTest,
            ["SheetLayout.Matches"] = SheetLayoutTest,
            ["SheetLayout.Measure"] = SheetLayoutTest,
            ["SheetTone.Apply"] = "Takes a span or a render target, which reflection cannot pass; SheetToneFuzzTests checks every path of it against a plain loop.",
        };

    /// <summary>Gets the public types other tests fuzz, each with the test that does and how.</summary>
    private static Dictionary<Type, string> FuzzedElsewhere => new()
        {
            [typeof(Binding.BoundView)] = BindingTest,
            [typeof(Binding.CommandLink)] = BindingTest,
            [typeof(Binding.ContentViewSlot<>)] = BindingTest,
            [typeof(Binding.DialogShow)] = BindingTest,
            [typeof(Binding.ItemTree<>)] = "Generic over items; ItemTreeFuzzTests checks the rows against any tree of items, back links and selection.",
            [typeof(Binding.ItemList<>)] = "Generic over items; ItemListFuzzTests checks the rows against a collection through any changes, selection and opening.",
            [typeof(Binding.ItemViewList<>)] = BindingTest,
            [typeof(Binding.InteractionRegistration<>)] = "Generic over interactions; InteractionPathFuzzTests checks the handler stays on the latest interaction through any changes of the path.",
            [typeof(Binding.LatestOwner<>)] = BindingTest,
            [typeof(Binding.PropertyObservable<,>)] = BindingTest,
            [typeof(Binding.PropertySubscription<,>)] = BindingTest,
            [typeof(Binding.ShownDialog)] = BindingTest,
            [typeof(PostedWork)] = BindingTest,
            [typeof(WindowSynchronizationContext)] = BindingTest,
            [typeof(ElementAccessibility)] = HostTest,
            [typeof(ElementHost)] = HostTest,
            [typeof(UiWindow)] = HostTest,
            [typeof(ShapeCache)] = "ShapeCacheFuzzTests looks up any corners, glyphs and shadows and trims, and every painter call here draws through a real cache.",
            [typeof(Sheets.TileCache)] = "TileCacheFuzzTests runs any adds, lookups, removals and budget changes against the cache's promises.",
            [typeof(Sheets.NeighbourPagePreparer)] = SheetViewTest,
            [typeof(Sheets.RenderRequest)] = SheetViewTest,
            [typeof(Sheets.RenderScheduler)] = SheetViewTest,
            [typeof(Sheets.SheetFrame)] = SheetViewTest,
            [typeof(Sheets.SheetRenderer)] = SheetViewTest,
        };

    /// <summary>Gets what the library offers to fuzz.</summary>
    private static PublicApiCatalogue Catalogue { get; } = PublicApiFuzz.Catalogue(Setup);

    /// <summary>Verifies that any member called on any value with any arguments, drawing into a frame, returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyCall_ReturnsOrRefuses() =>
        await Assert.That(PublicApiFuzz.SampleCalls(Setup, Catalogue)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that every member is fuzzed here, through the elements, or by a test its entry names, so none is left out by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMember_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PublicApiFuzz.Unfuzzed(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.Stale(Setup, Catalogue)).IsEmpty();
            await Assert.That(Catalogue.Fuzzed.Length).IsGreaterThan(Catalogue.Helpers.Length + Catalogue.Values.Length);
        }
    }

    /// <summary>
    /// Verifies that every public type of the library is fuzzed: an element by <see cref="ElementFuzzTests"/>, a static helper or a
    /// value by this test, any other type by the test its entry names, or else has no code of its own to fuzz.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPublicType_IsFuzzedOrHasNoCode()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PublicApiFuzz.UnfuzzedTypes(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.StaleTypes(Setup, Catalogue)).IsEmpty();
        }
    }

    /// <summary>Gets this library's own values for a type: what the frame supplies, a look around it, a character, or a control property.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> to fall back to the plain values and the type's constructor.</returns>
    private static Gen<object?>? Values(Type type, int depth) => type switch
    {
        _ when type == typeof(IFramePass) => Gen.Const((object?)FrameArgument.Pass),
        _ when type == typeof(ShapeCache) => Gen.Const((object?)FrameArgument.Shapes),
        _ when type == typeof(Core.Rendering.IRenderSurface) => Gen.Frequency(
            (FuzzCounts.Rare, Gen.Const((object?)null)),
            (FuzzCounts.Common, Gen.Select(Gen.Int[1, SurfaceSide], Gen.Int[1, SurfaceSide], static (width, height) => (object?)new SurfaceArgument(width, height)))),
        _ when type == typeof(ControlLook) => Gen.Select(Palettes(depth), Gen.Bool, static (palette, still) => (object?)new LookArgument(palette, still)),
        _ when type == typeof(System.Text.Rune) =>
            Gen.Int[0, char.MaxValue].Select(static value => (object?)(System.Text.Rune.IsValid(value) ? new System.Text.Rune(value) : System.Text.Rune.ReplacementChar)),
        _ => PropertyValues.For(type),
    };

    /// <summary>Gets palettes: the shipped ones and any built from their colours.</summary>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator.</returns>
    private static Gen<ControlPalette> Palettes(int depth)
    {
        var shipped = Gen.OneOf(SoftPalettes.Light, SoftPalettes.Dark, BreezePalettes.Light, BreezePalettes.Dark);
        return PublicApiFuzz.Build(Setup, typeof(ControlPalette), depth) is { } built
            ? Gen.Frequency((FuzzCounts.Common, shipped), (FuzzCounts.Rare, built.Select(static palette => (ControlPalette)palette!)))
            : shipped;
    }

    /// <summary>A CPU frame each call draws into, filling in the pass, the shape cache and looks built around them.</summary>
    private sealed class FrameScope : IFuzzScope
    {
        /// <summary>The side of the frame drawn into.</summary>
        private const int FrameSide = 48;

        /// <summary>The frame.</summary>
        private readonly CpuFrame _frame = new(FrameSide, FrameSide);

        /// <summary>The frame's pass.</summary>
        private readonly IFramePass _pass;

        /// <summary>The surfaces made for the call, let go with the frame.</summary>
        private readonly List<Core.Rendering.IRenderSurface> _surfaces = [];

        /// <summary>Initializes a new instance of the <see cref="FrameScope"/> class.</summary>
        public FrameScope() => _pass = _frame.Backend.BeginFrame();

        /// <inheritdoc/>
        public object? Resolve(object? argument) => argument switch
        {
            FrameArgument.Pass => _pass,
            FrameArgument.Shapes => _frame.Shapes,
            LookArgument look => new ControlLook(look.Palette, ControlMetrics.Default, _frame.Shapes, new BlockTextPainter()) { ReduceMotion = look.HoldStill },
            SurfaceArgument size => Keep(_frame.Shapes.Surfaces.Create(size.Width, size.Height)),
            _ => argument,
        };

        /// <inheritdoc/>
        public void Dispose()
        {
            _pass.Dispose();
            foreach (var surface in _surfaces)
            {
                surface.Dispose();
            }

            _frame.Dispose();
        }

        /// <summary>Keeps a surface to let go of with the frame.</summary>
        /// <param name="surface">The surface just made.</param>
        /// <returns>The same surface, for the call.</returns>
        private Core.Rendering.IRenderSurface Keep(Core.Rendering.IRenderSurface surface)
        {
            _surfaces.Add(surface);
            return surface;
        }
    }

    /// <summary>A surface to make on the frame's backend for the call.</summary>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    private sealed record SurfaceArgument(int Width, int Height);

    /// <summary>A look to build around the frame of the call.</summary>
    /// <param name="Palette">The colours.</param>
    /// <param name="HoldStill">Whether moving pictures hold still.</param>
    private sealed record LookArgument(ControlPalette Palette, bool HoldStill);
}
