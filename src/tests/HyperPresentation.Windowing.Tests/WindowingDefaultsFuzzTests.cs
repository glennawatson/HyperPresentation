// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the window system helpers against plain models over any input: walking any tree of screen reader elements, choosing a
/// render backend whatever the GPU does, reading any display scale, and the answers a window or frame pass gives when it does not
/// support something.
/// </summary>
public sealed class WindowingDefaultsFuzzTests
{
    /// <summary>The most nodes in a generated tree.</summary>
    private const int MostNodes = 8;

    /// <summary>The most calls in one run.</summary>
    private const int MostCalls = 12;

    /// <summary>The smallest scale a display is read as.</summary>
    private const double SmallestScale = 0.5;

    /// <summary>The largest scale a display is read as.</summary>
    private const double LargestScale = 8;

    /// <summary>A member of a window that a window may not support.</summary>
    private enum WindowMember
    {
        /// <summary>The system dialogs.</summary>
        Dialogs = 0,

        /// <summary>The state of the frame.</summary>
        Frame = 1,

        /// <summary>Dropped files.</summary>
        Drops = 2,

        /// <summary>Taking the front.</summary>
        Raise = 3,

        /// <summary>Changing size.</summary>
        Size = 4,

        /// <summary>Filling the screen.</summary>
        Maximize = 5,

        /// <summary>Starting a move.</summary>
        Move = 6,

        /// <summary>Starting a resize.</summary>
        Resize = 7,

        /// <summary>Leaving the screen.</summary>
        Minimize = 8,

        /// <summary>Asking to close.</summary>
        Close = 9,

        /// <summary>Placing the input method's window.</summary>
        TextArea = 10,

        /// <summary>Files and pictures on the clipboard.</summary>
        Clipboard = 11,

        /// <summary>Dragging files out.</summary>
        Drag = 12,
    }

    /// <summary>A member of a frame pass that a pass may not support.</summary>
    private enum PassMember
    {
        /// <summary>Sets a clip.</summary>
        SetClip = 0,

        /// <summary>Stops clipping.</summary>
        ClearClip = 1,

        /// <summary>Sets the opacity.</summary>
        SetOpacity = 2,

        /// <summary>Starts a trial of a kept group.</summary>
        BeginTrial = 3,

        /// <summary>Ends a trial.</summary>
        EndTrial = 4,

        /// <summary>Starts a kept group.</summary>
        BeginGroup = 5,

        /// <summary>Ends a kept group.</summary>
        EndGroup = 6,
    }

    /// <summary>What the GPU does when a backend is chosen.</summary>
    private enum GpuOutcome
    {
        /// <summary>There is no GPU.</summary>
        None = 0,

        /// <summary>A backend that works.</summary>
        Alive = 1,

        /// <summary>A backend that was lost.</summary>
        Dead = 2,

        /// <summary>The driver refuses.</summary>
        Refused = 3,

        /// <summary>The platform has no GPU path.</summary>
        Unsupported = 4,

        /// <summary>No library is installed.</summary>
        NoLibrary = 5,

        /// <summary>The library has no such function.</summary>
        NoFunction = 6,
    }

    /// <summary>Gets trees of nodes whose parents and children are any of the nodes, whether or not they agree.</summary>
    private static Gen<NodeShape[]> Trees { get; } = Gen.Select(
        Gen.Int[-1, MostNodes],
        Gen.Int[-1, MostNodes].Array[0, MostNodes],
        static (parent, children) => new NodeShape(parent, children)).Array[0, MostNodes];

    /// <summary>Verifies that every walk step matches a plain search of the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTree_WalksAsItIsLinked()
    {
        var checkedCases = 0;
        Gen.Select(Trees, Gen.Int[-1, MostNodes]).Sample(
            (shapes, id) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = new ShapeTree(shapes);
                var node = tree.Get(id);
                var parent = node is null ? null : tree.Get(node.ParentId);
                var siblings = parent?.Children ?? [];
                var at = Array.IndexOf(siblings, id);
                return AccessibleNavigation.Parent(tree, id) == (parent is null ? AccessibleNavigation.None : node!.ParentId)
                    && AccessibleNavigation.FirstChild(tree, id) == (node is { Children.Length: > 0 } ? node.Children[0] : AccessibleNavigation.None)
                    && AccessibleNavigation.LastChild(tree, id) == (node is { Children.Length: > 0 } ? node.Children[^1] : AccessibleNavigation.None)
                    && AccessibleNavigation.NextSibling(tree, id) == (at >= 0 && at + 1 < siblings.Length ? siblings[at + 1] : AccessibleNavigation.None)
                    && AccessibleNavigation.PreviousSibling(tree, id) == (at > 0 ? siblings[at - 1] : AccessibleNavigation.None);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a choice is read by any of its names, however it is spaced and capitalised, and no other text is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoiceText_IsReadByItsNames()
    {
        var checkedCases = 0;
        var named = Gen.Select(
            Gen.OneOf(
                new ChoiceText("cpu", RenderBackendPreference.Cpu),
                new ChoiceText("Processor", RenderBackendPreference.Cpu),
                new ChoiceText("SOFTWARE", RenderBackendPreference.Cpu),
                new ChoiceText("gpu", RenderBackendPreference.Gpu),
                new ChoiceText("auto", RenderBackendPreference.Gpu),
                new ChoiceText("automatic", RenderBackendPreference.Gpu),
                new ChoiceText("d3d11", RenderBackendPreference.Direct3D11),
                new ChoiceText("direct3d11", RenderBackendPreference.Direct3D11),
                new ChoiceText("dx11", RenderBackendPreference.Direct3D11),
                new ChoiceText("d3d12", RenderBackendPreference.Direct3D12),
                new ChoiceText("direct3d12", RenderBackendPreference.Direct3D12),
                new ChoiceText("dx12", RenderBackendPreference.Direct3D12),
                new ChoiceText("vulkan", RenderBackendPreference.Vulkan),
                new ChoiceText("vk", RenderBackendPreference.Vulkan)),
            Gen.Bool,
            Gen.OneOf(string.Empty, "  ", "\t"),
            static (name, capitals, space) => name with { Text = $"{space}{(capitals ? name.Text!.ToUpperInvariant() : name.Text)}{space}" });
        var unnamed = Gen.OneOf(Gen.Const((string?)null), Gen.String.Select(static text => (string?)$"?{text}")).Select(static text => new ChoiceText(text, null));
        Gen.OneOf(named, unnamed).Sample(
            choice =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RenderBackendChoices.Parse(choice.Text) == choice.Expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a window and its bridge are both kept and both closed, however often the pair is closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPair_ClosesBothItsParts()
    {
        var checkedCases = 0;
        Gen.Int[1, MostCalls].Sample(
            closes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var window = new StubPlatformWindow();
                var bridge = new RecordingAccessibilityBridge();
                var pair = new AccessibleWindow(window, bridge);
                var kept = ReferenceEquals(pair.Window, window) && ReferenceEquals(pair.Accessibility, bridge);
                for (var i = 0; i < closes; i++)
                {
                    pair.Dispose();
                }

                return kept && window.Disposed && bridge.Disposed;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the CPU is chosen exactly when asked for or when the GPU gives no live backend.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGpu_ChoosesTheCpuWhenItCannotDraw()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<RenderBackendPreference>(), Gen.Enum<GpuOutcome>()).Sample(
            (preference, outcome) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var gpu = new ChoiceBackend(outcome != GpuOutcome.Dead);
                var cpu = new ChoiceBackend(true);
                var choice = RenderBackendSelector.Choose(
                    preference,
                    outcome,
                    state => state switch
                    {
                        GpuOutcome.None => null,
                        GpuOutcome.Refused => throw new InvalidOperationException("refused"),
                        GpuOutcome.Unsupported => throw new PlatformNotSupportedException("unsupported"),
                        GpuOutcome.NoLibrary => throw new DllNotFoundException("missing"),
                        GpuOutcome.NoFunction => throw new EntryPointNotFoundException("missing"),
                        _ => gpu,
                    },
                    _ => cpu);
                var asked = preference == RenderBackendPreference.Cpu;
                var usesGpu = !asked && outcome == GpuOutcome.Alive;
                return ReferenceEquals(choice.Backend, usesGpu ? gpu : cpu)
                    && choice.FellBack == (!asked && !usesGpu)
                    && gpu.Disposed == (!asked && outcome == GpuOutcome.Dead);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any dpi or setting gives a scale within the limits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyScale_IsWithinTheLimits()
    {
        var checkedCases = 0;
        var numbers = Gen.OneOf(Gen.Double, Gen.OneOf(Gen.Const(double.NaN), Gen.Const(double.PositiveInfinity), Gen.Const(double.NegativeInfinity), Gen.Const(0.0)));
        var written = numbers.Select(static value => (string?)value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var settings = Gen.OneOf(Gen.Const((string?)null), Gen.String.Select(static text => (string?)text), written);
        Gen.Select(numbers, settings).Sample(
            (dpi, setting) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fromDpi = DisplayScale.FromDpi(dpi);
                var resolved = DisplayScale.Resolve(dpi, setting);
                var parsed = DisplayScale.TryParse(setting, out var scale);
                return fromDpi is >= SmallestScale and <= LargestScale && resolved is >= SmallestScale and <= LargestScale && (!parsed || scale > 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any call of a member a window or frame pass does not support does nothing and answers that it cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUnsupportedCall_AnswersThatItCannot()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<WindowMember>().Array[0, MostCalls], Gen.Enum<PassMember>().Array[0, MostCalls]).Sample(
            (windowCalls, passCalls) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using IPlatformWindow window = new BareWindow();
                using IFramePass pass = new BarePass();
                return Array.TrueForAll(windowCalls, member => CannotWindow(window, member)) && Array.TrueForAll(passCalls, member => CannotPass(pass, member));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Calls one member of a window that supports none of them.</summary>
    /// <param name="window">The window.</param>
    /// <param name="member">Which member.</param>
    /// <returns><see langword="true"/> when the answer was that it cannot.</returns>
    private static bool CannotWindow(IPlatformWindow window, WindowMember member)
    {
        switch (member)
        {
            case WindowMember.Dialogs:
            {
                return window.PickPaths(new(string.Empty, null, false, false, "Pick")) is null && window.ShowMessage(new("Title", "Message", default, default)) is null && window.PickColor(0) is null;
            }

            case WindowMember.Frame:
            {
                return !window.IsMaximized && !window.IsFullScreen && !window.IsActive && window.HasSystemFrame && window.SystemMonitor is null;
            }

            case WindowMember.Drops:
            {
                using var files = window.FileDrops.SubscribeSafe(static _ => { }, static _ => { });
                using var drops = window.Drops.SubscribeSafe(static _ => { }, static _ => { });
                using var compositions = window.Compositions.SubscribeSafe(static _ => { }, static _ => { });
                return files is not null && drops is not null && compositions is not null;
            }

            case >= WindowMember.TextArea:
            {
                return CannotExchange(window, member);
            }

            case WindowMember.Raise:
            {
                window.Raise();
                return true;
            }

            case WindowMember.Size:
            {
                window.SetSize(1, 1);
                return true;
            }

            case WindowMember.Maximize:
            {
                window.SetMaximized(true);
                return true;
            }

            case WindowMember.Move:
            {
                window.BeginMove();
                return true;
            }

            case WindowMember.Resize:
            {
                window.BeginResize(WindowEdges.Left);
                return true;
            }

            case WindowMember.Minimize:
            {
                window.Minimize();
                return true;
            }

            default:
            {
                window.AskToClose();
                return true;
            }
        }
    }

    /// <summary>Calls one member that exchanges data with a window that exchanges none.</summary>
    /// <param name="window">The window.</param>
    /// <param name="member">Which member.</param>
    /// <returns><see langword="true"/> when the answer was that it cannot.</returns>
    private static bool CannotExchange(IPlatformWindow window, WindowMember member)
    {
        switch (member)
        {
            case WindowMember.TextArea:
            {
                window.SetTextInputArea(new(1, 1, 1, 1));
                return true;
            }

            case WindowMember.Clipboard:
            {
                return !window.SetClipboardFiles([]) && window.GetClipboardFiles() is null
                    && !window.SetClipboardImage(new(1, 1, new byte[sizeof(uint)]), CancellationToken.None) && window.GetClipboardImage(CancellationToken.None) is null;
            }

            default:
            {
                return !window.StartFileDrag([]);
            }
        }
    }

    /// <summary>Calls one member of a pass that supports none of them.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="member">Which member.</param>
    /// <returns><see langword="true"/> when the answer was that it cannot.</returns>
    private static bool CannotPass(IFramePass pass, PassMember member)
    {
        switch (member)
        {
            case PassMember.SetClip:
            {
                pass.SetClip(default);
                return true;
            }

            case PassMember.ClearClip:
            {
                pass.ClearClip();
                return true;
            }

            case PassMember.SetOpacity:
            {
                pass.SetOpacity(0);
                return true;
            }

            case PassMember.BeginTrial:
            {
                return !pass.BeginKeptTrial();
            }

            case PassMember.EndTrial:
            {
                return !pass.EndKeptTrial();
            }

            case PassMember.BeginGroup:
            {
                pass.BeginKeptGroup();
                return true;
            }

            default:
            {
                pass.EndKeptGroup();
                return true;
            }
        }
    }

    /// <summary>A tree made of any links.</summary>
    /// <param name="shapes">The nodes, their ids their places.</param>
    private sealed class ShapeTree(NodeShape[] shapes) : IAccessibleTree
    {
        /// <inheritdoc/>
        public int RootId => 0;

        /// <inheritdoc/>
        public int FocusedId => -1;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes { get; } = Signal.Never<AccessibleChange>();

        /// <inheritdoc/>
        public AccessibleNode? Get(int id) =>
            id >= 0 && id < shapes.Length
                ? new(id, shapes[id].Parent, AccessibleRole.Paragraph, string.Empty, string.Empty, AccessibleStates.None, default, shapes[id].Children, 0, 0, 0, string.Empty, [], null, 0)
                : null;

        /// <inheritdoc/>
        public int HitTest(int x, int y) => -1;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => false;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;
    }

    /// <summary>A backend that is only chosen or let go.</summary>
    /// <param name="alive">Whether it works.</param>
    private sealed class ChoiceBackend(bool alive) : IRenderBackend
    {
        /// <summary>Gets a value indicating whether it was let go.</summary>
        public bool Disposed { get; private set; }

        /// <inheritdoc/>
        public RenderBackendKind Kind => RenderBackendKind.Cpu;

        /// <inheritdoc/>
        public IRenderSurfaceFactory Surfaces => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool IsAlive => alive && !Disposed;

        /// <inheritdoc/>
        public void Resize(in SurfaceSize size)
        {
        }

        /// <inheritdoc/>
        public IFramePass BeginFrame() => new BarePass();

        /// <inheritdoc/>
        public void Dispose() => Disposed = true;
    }

    /// <summary>A pass with only the members every pass must have.</summary>
    private sealed class BarePass : IFramePass
    {
        /// <inheritdoc/>
        public SurfaceSize Size => default;

        /// <inheritdoc/>
        public void Clear(uint argb)
        {
        }

        /// <inheritdoc/>
        public void FillRect(in LayoutRect area, uint argb)
        {
        }

        /// <inheritdoc/>
        public void DrawSurface(IRenderSurface surface, in LayoutRect destination, bool smooth)
        {
        }

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }

    /// <summary>A window with only the members every window must have.</summary>
    private sealed class BareWindow : IPlatformWindow
    {
        /// <inheritdoc/>
        public SurfaceSize ClientSize => default;

        /// <inheritdoc/>
        public ScreenPoint ScreenOrigin => default;

        /// <inheritdoc/>
        public long NativeHandle => 0;

        /// <inheritdoc/>
        public double Scale => 1;

        /// <inheritdoc/>
        public PlatformTraits Traits { get; } = new(InputConventions.Gnome, RenderBackendKind.Cpu);

        /// <inheritdoc/>
        public IRenderBackend Backend { get; } = new ChoiceBackend(true);

        /// <inheritdoc/>
        public IAccessibilityBridge Accessibility => new RecordingAccessibilityBridge();

        /// <inheritdoc/>
        public IObservable<RxVoid> Exposed { get; } = Signal.Never<RxVoid>();

        /// <inheritdoc/>
        public IObservable<SurfaceSize> Resized { get; } = Signal.Never<SurfaceSize>();

        /// <inheritdoc/>
        public IObservable<RxVoid> CloseRequested { get; } = Signal.Never<RxVoid>();

        /// <inheritdoc/>
        public IObservable<WindowStates> StateChanged { get; } = Signal.Never<WindowStates>();

        /// <inheritdoc/>
        public IObservable<SurfaceSize> Reconnected { get; } = Signal.Never<SurfaceSize>();

        /// <inheritdoc/>
        public IObservable<RxVoid> DisplaysChanged { get; } = Signal.Never<RxVoid>();

        /// <inheritdoc/>
        public IObservable<KeyInput> KeyDown { get; } = Signal.Never<KeyInput>();

        /// <inheritdoc/>
        public IObservable<KeyInput> KeyUp { get; } = Signal.Never<KeyInput>();

        /// <inheritdoc/>
        public IObservable<TypedCharacter> TextInput { get; } = Signal.Never<TypedCharacter>();

        /// <inheritdoc/>
        public IObservable<PointerInput> PointerDown { get; } = Signal.Never<PointerInput>();

        /// <inheritdoc/>
        public IObservable<PointerInput> PointerUp { get; } = Signal.Never<PointerInput>();

        /// <inheritdoc/>
        public IObservable<PointerInput> PointerMoved { get; } = Signal.Never<PointerInput>();

        /// <inheritdoc/>
        public IObservable<PointerInput> PointerCancelled { get; } = Signal.Never<PointerInput>();

        /// <inheritdoc/>
        public IObservable<RxVoid> PointerLeft { get; } = Signal.Never<RxVoid>();

        /// <inheritdoc/>
        public IObservable<ScrollInput> Scrolled { get; } = Signal.Never<ScrollInput>();

        /// <inheritdoc/>
        public IObservable<SurroundingDeletion> SurroundingDeleted { get; } = Signal.Never<SurroundingDeletion>();

        /// <inheritdoc/>
        public IObservable<SurroundingSelection> SurroundingSelected { get; } = Signal.Never<SurroundingSelection>();

        /// <inheritdoc/>
        public void SetTitle(string title)
        {
        }

        /// <inheritdoc/>
        public void SetFullScreen(bool on)
        {
        }

        /// <inheritdoc/>
        public void SetCursor(PointerCursor cursor)
        {
        }

        /// <inheritdoc/>
        public void SetClipboardText(string text)
        {
        }

        /// <inheritdoc/>
        public string? GetClipboardText() => null;

        /// <inheritdoc/>
        public void RequestFrame()
        {
        }

        /// <inheritdoc/>
        public void Wake()
        {
        }

        /// <inheritdoc/>
        public void PumpEvents(int timeoutMilliseconds)
        {
        }

        /// <inheritdoc/>
        public void Show()
        {
        }

        /// <inheritdoc/>
        public void Close()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => Backend.Dispose();
    }

    /// <summary>A node's links.</summary>
    /// <param name="Parent">The parent's id.</param>
    /// <param name="Children">The children's ids.</param>
    private sealed record NodeShape(int Parent, int[] Children);

    /// <summary>The text of a choice and what it names.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Expected">The preference it names, or <see langword="null"/>.</param>
    private sealed record ChoiceText(string? Text, RenderBackendPreference? Expected);
}
