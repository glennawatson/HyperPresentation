// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// The controls library's public API as the test generator writes it: a call of every static helper and every value's members, each
/// drawing into its own CPU frame, and what is left to other tests. A member that takes an element, its host or its window is a step
/// of an element's own work, so <see cref="ElementFuzzTests"/> fuzzes it through the elements that call it.
/// </summary>
[FuzzPublicApi(typeof(IElement))]
[FuzzBuildFrom(typeof(TextStyle))]
[FuzzBuildFrom(typeof(Core.Layout.LayoutRect))]
[FuzzScope(typeof(FrameScope))]
[FuzzValuesFrom(typeof(PropertyValues))]
[FuzzValuesFrom(typeof(FuzzInputs))]
[FuzzOwnedElsewhere(typeof(IElement))]
[FuzzSuppliedElsewhere(typeof(IElement))]
[FuzzSuppliedElsewhere(typeof(ElementHost))]
[FuzzSuppliedElsewhere(typeof(UiWindow))]
[FuzzSuppliedElsewhere(typeof(MessageRequest))]
[FuzzSuppliedElsewhere(typeof(ITextClipboard))]
[FuzzExplained("BindingPaths.Then", BindingTest)]
[FuzzExplained("BindingPaths.WriteBack", BindingTest)]
[FuzzExplained("PropertyChanges.Observe", BindingTest)]
[FuzzExplained("WindowTitles.Follow", BindingTest)]
[FuzzExplained("TranslatedTexts.Follow", "Takes the app's translation as a function; TranslatedTextsTests follows any texts through any changes of language.")]
[FuzzExplained("InteractionPaths.Follow", $"Generic over interactions. {InteractionTest}")]
[FuzzExplained("CancellationExtensions.ThrowWhenCancelled", "Generic over a signal; CancellationExtensionsFuzzTests checks it against a model.")]
[FuzzExplained("ImagePixels.Decode", ImagePixelsTest)]
[FuzzExplained("ImagePixels.DecodeFrame", ImagePixelsTest)]
[FuzzExplained("ImagePixels.FromDecoded", ImagePixelsTest)]
[FuzzExplained("ImagePixels.LoadAsync", ImagePixelsTest)]
[FuzzExplained("ImagePixels.LoadSvgAsync", ImagePixelsTest)]
[FuzzExplained("ImagePixels.RenderSvg", ImagePixelsTest)]
[FuzzExplained("ImagePixels.SaveAsync", ImagePixelsTest)]
[FuzzExplained("SheetLayout.Arrange", SheetLayoutTest)]
[FuzzExplained("SheetLayout.Matches", SheetLayoutTest)]
[FuzzExplained("SheetLayout.Measure", SheetLayoutTest)]
[FuzzedElsewhere(typeof(BoundView), BindingTest)]
[FuzzedElsewhere(typeof(CommandLink), BindingTest)]
[FuzzedElsewhere(typeof(ContentViewSlot<>), BindingTest)]
[FuzzedElsewhere(typeof(DialogShow), BindingTest)]
[FuzzedElsewhere(typeof(ItemTree<>), "Generic over items; ItemTreeFuzzTests checks the rows against any tree of items, back links and selection.")]
[FuzzedElsewhere(typeof(ItemList<>), "Generic over items; ItemListFuzzTests checks the rows against a collection through any changes, selection and opening.")]
[FuzzedElsewhere(typeof(ItemViewList<>), BindingTest)]
[FuzzedElsewhere(typeof(InteractionRegistration<>), $"Generic over interactions. {InteractionTest}")]
[FuzzedElsewhere(typeof(LatestOwner<>), BindingTest)]
[FuzzedElsewhere(typeof(PropertyObservable<,>), BindingTest)]
[FuzzedElsewhere(typeof(PropertySubscription<,>), BindingTest)]
[FuzzedElsewhere(typeof(ShownDialog), BindingTest)]
[FuzzedElsewhere(typeof(PostedWork), BindingTest)]
[FuzzedElsewhere(typeof(WindowSynchronizationContext), BindingTest)]
[FuzzedElsewhere(typeof(ElementAccessibility), HostTest)]
[FuzzedElsewhere(typeof(ElementHost), HostTest)]
[FuzzedElsewhere(typeof(UiWindow), HostTest)]
[FuzzedElsewhere(typeof(UiWindowGroup), "UiWindowGroupFuzzTests opens, closes, lets go of, posts to and pumps any windows and checks the group against a list.")]
[FuzzedElsewhere(typeof(ShapeCache), "ShapeCacheFuzzTests looks up any corners, glyphs and shadows and trims, and every painter call here draws through a real cache.")]
[FuzzedElsewhere(typeof(TileCache), "TileCacheFuzzTests runs any adds, lookups, removals and budget changes against the cache's promises.")]
[FuzzedElsewhere(typeof(NeighbourPagePreparer), SheetViewTest)]
[FuzzedElsewhere(typeof(RenderRequest), SheetViewTest)]
[FuzzedElsewhere(typeof(RenderScheduler), SheetViewTest)]
[FuzzedElsewhere(typeof(SheetFrame), SheetViewTest)]
[FuzzedElsewhere(typeof(SheetRenderer), SheetViewTest)]
[FuzzedElsewhere(typeof(InkStroke), InkPadTest)]
[FuzzedElsewhere(typeof(InkFill), InkPadTest)]
[FuzzExplained("BindingPaths.Write", BindingTest)]
[FuzzExplained("ElementImages.Upload", "Uploads into a backend's surfaces; PictureElementsTests uploads pictures on a real frame, and ElementFuzzTests draws every image view.")]
[FuzzExplained("ElementMenus.RowBounds", "Takes an open menu, which a host makes; ElementMenusTests measures rows of open menus, submenus and menus clipped to the window.")]
[FuzzExplained("ImagePixels.Limited", "ImagePixelsTests checks it at and past the limit, and ImagePixelsFuzzTests decodes images of any size through it.")]
[FuzzExplained("VideoPlayback.PlayAsync", VideoTest)]
[FuzzExplained("VideoPlayback.CreateDecoder", VideoTest)]
[FuzzExplained("VideoPlayback.DecodeAsync", VideoTest)]
[FuzzExplained("VideoPlayback.FlushAsync", VideoTest)]
[FuzzExplained("FileDialogPaths.TitleOf", FileDialogTest)]
[FuzzExplained("FileDialogPaths.AcceptLabel", FileDialogTest)]
[FuzzExplained("FileDialogPaths.EffectiveFilters", FileDialogTest)]
[FuzzExplained("FileDialogPaths.FormatFilter", FileDialogTest)]
[FuzzExplained("FileDialogPaths.MatchesFilter", FileDialogTest)]
[FuzzExplained("FileDialogPaths.ApplySaveExtension", FileDialogTest)]
[FuzzExplained("FileDialogPaths.ListEntries", FileDialogTest)]
[FuzzExplained("GlyphRaster.Outline", GlyphTest)]
[FuzzExplained("GlyphRaster.Star", GlyphTest)]
[FuzzExplained("MemoryPressure.IsShort", "Takes a tile cache; MemoryPressureTests.IsShort_AsksTheSystemOnlyWhenTheCacheHasRoom checks it with full and roomy caches.")]
[FuzzedElsewhere(typeof(TranslatedList), "Made by TranslatedTexts.Follow; TranslatedTextsTests.List_ShowsWholeListsAsTheLanguageChanges drives it through changes of language.")]
[FuzzedElsewhere(typeof(CanvasAccessibility), CanvasReaderTest)]
[FuzzedElsewhere(typeof(CanvasAccessibilityMount), CanvasReaderTest)]
[FuzzedElsewhere(typeof(CanvasAccessibleId), CanvasReaderTest)]
[FuzzedElsewhere(typeof(OpenMenu), "Made by a host as a menu opens; OpenMenuTests puts the Back row first and ElementMenusTests drives open menus with the pointer and keys.")]
[FuzzedElsewhere(typeof(StackedLayer), "Kept by a host under a newer dialog; ElementStackingTests stacks dialogs and popovers and checks the keyboard returns.")]
[FuzzedElsewhere(typeof(VideoPresentation), "VideoPresentationTests publishes pictures, swaps surfaces and disposes during playback, and VideoPlaybackTests presents decoded video through it.")]
[FuzzedElsewhere(typeof(VideoSession), VideoTest)]
[FuzzedElsewhere(typeof(BackendResources), "Made for a window's backend; UiWindowRunTests attaches windows that make them and Dispose_ReleasesWhatItOwns lets them go.")]
[FuzzedElsewhere(typeof(WindowClipboard), "Passes text to a platform window; WindowClipboardFuzzTests round-trips any text through a stand-in window.")]
[FuzzedElsewhere(typeof(SurfaceTable<>), "Generic over keys; ShapeCache keeps its corners, glyphs and shadows in three, and ShapeCacheFuzzTests looks up any of them.")]
internal static partial class ControlsApi
{
    /// <summary>Why the video playback members are left to their own test.</summary>
    private const string VideoTest =
        "Reads media files and decodes video; VideoPlaybackTests plays unknown formats, skips audio and unsupported tracks, and presents decoded pictures.";

    /// <summary>Why the file chooser paths are left to their own test.</summary>
    private const string FileDialogTest =
        "Takes a file picker request or reads folders; FileDialogsTests drives the drawn chooser through every kind of request, roots, missing folders and wildcard filters.";

    /// <summary>Why the glyph outlines are left to the shape cache test.</summary>
    private const string GlyphTest = "Writes into an image path; ShapeCacheFuzzTests draws every glyph kind through GlyphRaster.Write, which outlines each.";

    /// <summary>Why the canvas reader parts are left to their own test.</summary>
    private const string CanvasReaderTest =
        "Links a canvas's own reader tree to its host's; CanvasAccessibilityTests maps hits, focus, actions and carets and drops changes from mounts let go.";

    /// <summary>Why the image members are left to their own test.</summary>
    private const string ImagePixelsTest =
        "Takes a cancellation token, and some a file path that random text would write files at; ImagePixelsFuzzTests fuzzes each with encoded, damaged and random images in a folder of its own.";

    /// <summary>Why the hosting types are left to the element test.</summary>
    private const string HostTest =
        "Hosts elements for a window; ElementFuzzTests attaches every element to a UiWindow, sends it any input through its ElementHost, "
        + "and asks its ElementAccessibility tree what a screen reader would.";

    /// <summary>Why the ink types are left to the ink pad test.</summary>
    private const string InkPadTest = "InkPadFuzzTests draws any gestures on a pad and checks each stroke and the outline its ink is filled from.";

    /// <summary>Why the rendering types are left to the sheet view test.</summary>
    private const string SheetViewTest =
        "Renders sheets on worker threads, made and fed by a sheet view; SheetViewFuzzTests drives a view of real documents through a real renderer "
        + "with any input, and checks no render thread fails.";

    /// <summary>Why the binding runtime is left to its own test.</summary>
    private const string BindingTest =
        "Generic over view models, or linked to element trees and the window thread; BindingFuzzTests checks each against a plain model "
        + "and LibraryBindingTests drives the code a layout generates through it.";

    /// <summary>Why the interaction paths are left to their own test.</summary>
    private const string InteractionTest = "InteractionPathFuzzTests checks the handler stays on the latest interaction through any changes of the path.";

    /// <summary>Why the layout members are left to their own test.</summary>
    private const string SheetLayoutTest = "Takes a sheet source; SheetLayoutFuzzTests lays out sheets of any sizes and arrangements through it and checks the result.";

    /// <summary>The largest side of a surface made for a call.</summary>
    private const int SurfaceSide = 64;

    /// <summary>Gets the pass of the call's frame.</summary>
    private static Gen<Func<FrameScope, IFramePass>> Passes { get; } = Gen.Const<Func<FrameScope, IFramePass>>(static scope => scope.Pass);

    /// <summary>Gets the shape cache of the call's frame.</summary>
    private static Gen<Func<FrameScope, ShapeCache>> ShapeCaches { get; } = Gen.Const<Func<FrameScope, ShapeCache>>(static scope => scope.Shapes);

    /// <summary>Gets surfaces of any size made on the call's frame, or now and then none.</summary>
    private static Gen<Func<FrameScope, IRenderSurface?>> Surfaces { get; } = Gen.Frequency(
        (FuzzCounts.Rare, Gen.Const<Func<FrameScope, IRenderSurface?>>(static _ => null)),
        (FuzzCounts.Common, Gen.Select(Gen.Int[1, SurfaceSide], Gen.Int[1, SurfaceSide], static (width, height) => (Func<FrameScope, IRenderSurface?>)(scope => scope.Surface(width, height)))));

    /// <summary>Gets looks built around the call's frame from the shipped palettes, holding still or not.</summary>
    private static Gen<Func<FrameScope, ControlLook>> Looks { get; } = Gen.Select(
        Gen.OneOf(SoftPalettes.Light, SoftPalettes.Dark, BreezePalettes.Light, BreezePalettes.Dark),
        Gen.Bool,
        static (palette, still) => (Func<FrameScope, ControlLook>)(scope => scope.Look(palette, still)));
}
