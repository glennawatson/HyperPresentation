// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Opens and leaves screens in any order, quickly and with icons that two screens share, drawing their icons as they go, and checks what is
/// held after each step against a model of the screens that are open: leaving a screen frees what no open screen needs, and leaving them all
/// frees everything.
/// </summary>
public sealed class ScreenLifetimeFuzzTests
{
    /// <summary>How many different icons the screens choose from.</summary>
    private const int Assets = 6;

    /// <summary>How many screens there are.</summary>
    private const int Screens = 5;

    /// <summary>The most steps one run takes.</summary>
    private const int MostSteps = 60;

    /// <summary>The number the opacity of an icon's pixels cycles through, above the icon's number.</summary>
    private const int Cycle = 2;

    /// <summary>The action that hides a view.</summary>
    private const int Hide = 0;

    /// <summary>The action that shows a view.</summary>
    private const int Show = 1;

    /// <summary>The action that takes a view out of its box without disposing it.</summary>
    private const int Remove = 2;

    /// <summary>The action that adds a view to its box again.</summary>
    private const int Add = 3;

    /// <summary>The action that shows the box of a view; the last of the actions.</summary>
    private const int ShowBox = 5;

    /// <summary>Fuzzes opening, drawing and leaving screens against a model of what each open screen needs.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyOrderOfScreens_HoldsOnlyWhatTheOpenScreensNeed()
    {
        var picks = Gen.Int[1, (1 << Assets) - 1].Array[Screens];
        var steps = Gen.Select(
            Gen.Int[0, Screens - 1],
            Gen.Int[0, Assets - 1],
            Gen.Int[0, BakedSamples.Colors.Length - 1],
            Gen.Int[0, BakedSamples.Sizes().Length - 1],
            static (screen, asset, color, size) => new Step(screen, asset, color, size));
        Gen.Select(picks, steps.Array[1, MostSteps]).Sample(
            static (picks, steps) =>
            {
                using var run = new Run(picks);
                foreach (var step in steps)
                {
                    run.Take(step);
                }

                run.Finish();
            },
            iter: FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Fuzzes hiding, showing, removing and adding views, and hiding their boxes, with icons the views share, against a model of which views are
    /// on show: a view that is hidden, out of its box or in a hidden box holds nothing, one that is on show holds its icons again, and taking the
    /// window down frees everything.
    /// </summary>
    [Test]
    [Category("Fuzz")]
    public void AnyHideShowRemoveAndAdd_HoldsOnlyWhatTheViewsOnShowNeed()
    {
        var picks = Gen.Int[1, (1 << Assets) - 1].Array[Screens];
        var steps = Gen.Select(
            Gen.Int[Hide, ShowBox],
            Gen.Int[0, Screens - 1],
            Gen.Int[0, Assets - 1],
            Gen.Int[0, BakedSamples.Colors.Length - 1],
            Gen.Int[0, BakedSamples.Sizes().Length - 1],
            static (action, view, asset, color, size) => new TreeStep(action, view, asset, color, size));
        Gen.Select(picks, steps.Array[1, MostSteps]).Sample(
            static (picks, steps) =>
            {
                using var run = new TreeRun(picks);
                foreach (var step in steps)
                {
                    run.Take(step);
                }

                run.Finish();
            },
            iter: FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that hiding a view lets go of its icons and showing it loads them again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HidingAView_LetsGoOfItsIconsAndShowingLoadsThemAgain()
    {
        using var run = new TreeRun([1, 1 << 1, 1 << Cycle, 1 << (Cycle + 1), 1 << (Cycle + Cycle)]);
        var all = run.Held;

        run.Take(new(Hide, 0, 0, 0, 0));
        run.Take(new(Remove, 1, 0, 0, 0));
        var fewer = run.Held;
        var fewerBytes = run.HeldBytes;
        run.Take(new(Show, 0, 0, 0, 0));
        run.Take(new(Add, 1, 0, 0, 0));

        await Assert.That(all).IsEqualTo(Screens);
        await Assert.That(fewer).IsEqualTo(Screens - Cycle);
        await Assert.That(run.Held).IsEqualTo(Screens);
        await Assert.That(fewerBytes).IsLessThan(run.HeldBytes);
    }

    /// <summary>Verifies that the memory of an icon's tables and surfaces is counted as let go when the screen leaves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeavingAScreen_LetsGoOfTheBytesItHeld()
    {
        using var frame = new CpuFrame(BakedSamples.Large, BakedSamples.Large);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var lease = set.Open(ScreenOf(0, 1));
        _ = set.TryGet("icon0", out var image);
        _ = frame.Shapes.Icon(new(image!, BakedSamples.Large, image!.ColorFor(BakedSamples.Colors[0])));
        var held = set.HeldBytes;
        var surfaces = frame.Shapes.IconBytes;

        lease.Dispose();

        await Assert.That(held).IsGreaterThan(0);
        await Assert.That(surfaces).IsGreaterThan(0);
        await Assert.That(set.HeldBytes).IsEqualTo(0);
        await Assert.That(frame.Shapes.IconBytes).IsEqualTo(0);
    }

    /// <summary>Makes a screen that needs the icons a bit pattern picks.</summary>
    /// <param name="number">Which screen it is.</param>
    /// <param name="pick">The icons, one bit each.</param>
    /// <returns>The screen.</returns>
    private static BakedScreen ScreenOf(int number, int pick)
    {
        var icons = new List<NamedIcon>();
        for (var asset = 0; asset < Assets; asset++)
        {
            if ((pick & (1 << asset)) != 0)
            {
                icons.Add(new($"icon{asset}", Bytes(asset)));
            }
        }

        return BakedBytes.Screen($"Screen{number}", BakeTarget.Vulkan, [.. icons]);
    }

    /// <summary>Makes the baked bytes of an icon: the same bytes each time for one number, and different pixels for different numbers.</summary>
    /// <param name="asset">The icon's number.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bytes(int asset) => BakedBytes.Mask(BakeTarget.Vulkan, BakedSamples.Sizes(), (size, x, y) => (byte)(((x + y + asset) % (asset + Cycle)) * size));

    /// <summary>Draws an icon's surface if a screen that is on show has the icon, as a control would, and notes the surface.</summary>
    /// <param name="set">The window's icons.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="drawn">The surfaces drawn.</param>
    /// <param name="asset">Which icon.</param>
    /// <param name="color">Which colour.</param>
    /// <param name="size">Which of the baked sizes.</param>
    private static void DrawIcon(IconSet set, CpuFrame frame, HashSet<DrawnSurface> drawn, int asset, int color, int size)
    {
        if (!set.TryGet($"icon{asset}", out var image))
        {
            return;
        }

        var side = BakedSamples.Sizes()[size];
        var argb = image.ColorFor(BakedSamples.Colors[color]);
        _ = frame.Shapes.Icon(new(image, side, argb));
        _ = drawn.Add(new(image.Id, side, argb));
    }

    /// <summary>Gets the icons the screens that are open need.</summary>
    /// <param name="picks">Which icons each screen needs, one bit each.</param>
    /// <param name="isOpen">Tells whether a screen is open.</param>
    /// <returns>The numbers of the icons.</returns>
    private static HashSet<int> NeededBy(int[] picks, Func<int, bool> isOpen)
    {
        var needed = new HashSet<int>();
        for (var i = 0; i < Screens; i++)
        {
            for (var asset = 0; isOpen(i) && asset < Assets; asset++)
            {
                if ((picks[i] & (1 << asset)) != 0)
                {
                    _ = needed.Add(asset);
                }
            }
        }

        return needed;
    }

    /// <summary>Gets the identities of some icons.</summary>
    /// <param name="assets">The numbers of the icons.</param>
    /// <param name="ids">The identity of each icon.</param>
    /// <returns>The identities.</returns>
    private static HashSet<long> IdsOf(HashSet<int> assets, long[] ids)
    {
        var live = new HashSet<long>();
        foreach (var asset in assets)
        {
            _ = live.Add(ids[asset]);
        }

        return live;
    }

    /// <summary>A surface the model expects the cache to hold.</summary>
    /// <param name="Id">The icon's identity.</param>
    /// <param name="Size">The size.</param>
    /// <param name="Color">The colour.</param>
    private readonly record struct DrawnSurface(long Id, int Size, uint Color);

    /// <summary>A window with some screens, and a model of what the open ones need.</summary>
    private sealed class Run : IDisposable
    {
        /// <summary>The frame the icons are drawn into.</summary>
        private readonly CpuFrame _frame = new(BakedSamples.Large, BakedSamples.Large);

        /// <summary>The window's icons.</summary>
        private readonly IconSet _set;

        /// <summary>Which icons each screen needs, one bit each.</summary>
        private readonly int[] _picks;

        /// <summary>The screens.</summary>
        private readonly BakedScreen[] _screens = new BakedScreen[Screens];

        /// <summary>The hold of each screen that is open, or <see langword="null"/>.</summary>
        private readonly IconLease?[] _leases = new IconLease?[Screens];

        /// <summary>The surfaces the model expects.</summary>
        private readonly HashSet<DrawnSurface> _drawn = [];

        /// <summary>The identity of each icon.</summary>
        private readonly long[] _ids = new long[Assets];

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        /// <param name="picks">Which icons each screen needs.</param>
        internal Run(int[] picks)
        {
            _picks = picks;
            _set = new(BakeTarget.Vulkan, _frame.Shapes);
            for (var i = 0; i < Screens; i++)
            {
                _screens[i] = ScreenOf(i, picks[i]);
            }

            for (var asset = 0; asset < Assets; asset++)
            {
                var bytes = Bytes(asset);
                _ids[asset] = IconImage.Open($"icon{asset}", BakeTarget.Vulkan, _ => bytes, 0).Id;
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _set.Dispose();
            _frame.Dispose();
        }

        /// <summary>Opens or leaves a screen, draws an icon, and checks what is held.</summary>
        /// <param name="step">The step.</param>
        /// <exception cref="InvalidOperationException">What is held is not what the open screens need.</exception>
        internal void Take(Step step)
        {
            if (_leases[step.Screen] is { } open)
            {
                open.Dispose();
                _leases[step.Screen] = null;
                var needed = Needed();
                _ = _drawn.RemoveWhere(surface => !needed.Contains(surface.Id));
            }
            else
            {
                _leases[step.Screen] = _set.Open(_screens[step.Screen]);
            }

            Draw(step);
            var names = NeededAssets().Count;
            if (_set.Count != names || _set.AssetCount != names || _frame.Shapes.IconCount != _drawn.Count)
            {
                throw new InvalidOperationException($"The set holds {_set.Count} icons and {_frame.Shapes.IconCount} surfaces, not the {names} and {_drawn.Count} the open screens need.");
            }
        }

        /// <summary>Leaves every screen and checks that nothing is held.</summary>
        /// <exception cref="InvalidOperationException">Something is still held.</exception>
        internal void Finish()
        {
            foreach (var lease in _leases)
            {
                lease?.Dispose();
            }

            if (_set.Count != 0 || _set.AssetCount != 0 || _set.HeldBytes != 0 || _set.SurfaceCount != 0 || _frame.Shapes.IconCount != 0 || _frame.Shapes.IconBytes != 0)
            {
                throw new InvalidOperationException("Leaving every screen did not bring everything back to zero.");
            }
        }

        /// <summary>Draws an icon's surface if a screen that is open has the icon, as a control would.</summary>
        /// <param name="step">The step.</param>
        private void Draw(Step step) => DrawIcon(_set, _frame, _drawn, step.Asset, step.Color, step.Size);

        /// <summary>Gets the icons the open screens need.</summary>
        /// <returns>The numbers of the icons.</returns>
        private HashSet<int> NeededAssets() => NeededBy(_picks, i => _leases[i] is not null);

        /// <summary>Gets the identities of the icons the open screens need.</summary>
        /// <returns>The identities.</returns>
        private HashSet<long> Needed() => IdsOf(NeededAssets(), _ids);
    }

    /// <summary>A window that holds views in two boxes, and a model of which views are on show.</summary>
    private sealed class TreeRun : IDisposable
    {
        /// <summary>How many boxes hold the views.</summary>
        private const int Boxes = 2;

        /// <summary>The action that hides the box of a view.</summary>
        private const int HideBox = ShowBox - 1;

        /// <summary>The frame the icons are drawn into.</summary>
        private readonly CpuFrame _frame = new(BakedSamples.Large, BakedSamples.Large);

        /// <summary>The window's icons.</summary>
        private readonly IconSet _set;

        /// <summary>The host of the window.</summary>
        private readonly ElementHost _host;

        /// <summary>The boxes, which are in the window.</summary>
        private readonly Column[] _boxes = [new(), new()];

        /// <summary>The views, each the top of a screen.</summary>
        private readonly Column[] _views = new Column[Screens];

        /// <summary>Which icons each view's screen needs, one bit each.</summary>
        private readonly int[] _picks;

        /// <summary>Whether each view is in its box.</summary>
        private readonly bool[] _inBox = new bool[Screens];

        /// <summary>Whether each view is shown, not hidden.</summary>
        private readonly bool[] _shown = new bool[Screens];

        /// <summary>Whether each box is shown, not hidden.</summary>
        private readonly bool[] _boxShown = [true, true];

        /// <summary>The surfaces the model expects.</summary>
        private readonly HashSet<DrawnSurface> _drawn = [];

        /// <summary>The identity of each icon.</summary>
        private readonly long[] _ids = new long[Assets];

        /// <summary>Initializes a new instance of the <see cref="TreeRun"/> class with every view in its box and shown.</summary>
        /// <param name="picks">Which icons each view's screen needs.</param>
        internal TreeRun(int[] picks)
        {
            _picks = picks;
            _set = new(BakeTarget.Vulkan, _frame.Shapes);
            var window = new Column();
            window.Add(_boxes[0]);
            window.Add(_boxes[1]);
            _host = ElementHost.Attach(window, TestLook.For(_frame.Shapes) with { Icons = _set });
            for (var i = 0; i < Screens; i++)
            {
                _views[i] = new();
                _views[i].ElementState.Screen = ScreenOf(i, picks[i]);
                _boxes[i % Boxes].Add(_views[i]);
                _inBox[i] = true;
                _shown[i] = true;
            }

            for (var asset = 0; asset < Assets; asset++)
            {
                var bytes = Bytes(asset);
                _ids[asset] = IconImage.Open($"icon{asset}", BakeTarget.Vulkan, _ => bytes, 0).Id;
            }
        }

        /// <summary>Gets how many icons the set holds.</summary>
        internal int Held => _set.Count;

        /// <summary>Gets the memory the set holds for its icons.</summary>
        internal long HeldBytes => _set.HeldBytes;

        /// <inheritdoc/>
        public void Dispose()
        {
            _host.Dispose();
            _set.Dispose();
            _frame.Dispose();
        }

        /// <summary>Hides, shows, removes or adds a view or a box, draws an icon, and checks what is held.</summary>
        /// <param name="step">The step.</param>
        /// <exception cref="InvalidOperationException">What is held is not what the views on show need.</exception>
        internal void Take(TreeStep step)
        {
            var box = step.View % Boxes;
            switch (step.Action)
            {
                case Hide:
                {
                    _views[step.View].IsVisible = false;
                    _shown[step.View] = false;
                    break;
                }

                case Show:
                {
                    _views[step.View].IsVisible = true;
                    _shown[step.View] = true;
                    break;
                }

                case Remove:
                {
                    _inBox[step.View] = !Panels.Remove(_boxes[box], _views[step.View]) && _inBox[step.View];
                    break;
                }

                case Add:
                {
                    AddToBox(step.View, box);
                    break;
                }

                case HideBox:
                {
                    _boxes[box].IsVisible = false;
                    _boxShown[box] = false;
                    break;
                }

                default:
                {
                    _boxes[box].IsVisible = true;
                    _boxShown[box] = true;
                    break;
                }
            }

            var needed = NeededBy(_picks, OnShow);
            var ids = IdsOf(needed, _ids);
            _ = _drawn.RemoveWhere(surface => !ids.Contains(surface.Id));
            DrawIcon(_set, _frame, _drawn, step.Asset, step.Color, step.Size);
            if (_set.Count != needed.Count || _set.AssetCount != needed.Count || _frame.Shapes.IconCount != _drawn.Count)
            {
                throw new InvalidOperationException($"The set holds {_set.Count} icons and {_frame.Shapes.IconCount} surfaces, not the {needed.Count} and {_drawn.Count} the views on show need.");
            }
        }

        /// <summary>Takes the host down and checks that nothing is held.</summary>
        /// <exception cref="InvalidOperationException">Something is still held.</exception>
        internal void Finish()
        {
            _host.Dispose();
            if (_set.Count != 0 || _set.AssetCount != 0 || _set.HeldBytes != 0 || _set.SurfaceCount != 0 || _frame.Shapes.IconCount != 0 || _frame.Shapes.IconBytes != 0)
            {
                throw new InvalidOperationException("Taking the window down did not bring everything back to zero.");
            }
        }

        /// <summary>Adds a view to its box if it is not in it.</summary>
        /// <param name="view">The view.</param>
        /// <param name="box">The box.</param>
        private void AddToBox(int view, int box)
        {
            if (_inBox[view])
            {
                return;
            }

            _boxes[box].Add(_views[view]);
            _inBox[view] = true;
        }

        /// <summary>Tells whether a view is on show: in its box, not hidden, and in a box that is not hidden.</summary>
        /// <param name="view">The view.</param>
        /// <returns><see langword="true"/> when it is.</returns>
        private bool OnShow(int view) => _inBox[view] && _shown[view] && _boxShown[view % Boxes];
    }

    /// <summary>One step of a tree run: a view or a box is hidden, shown, removed or added, then an icon is drawn.</summary>
    /// <param name="Action">What happens: hide, show, remove or add a view, or hide or show its box.</param>
    /// <param name="View">Which view it happens to; its box is the one that holds it.</param>
    /// <param name="Asset">Which icon is drawn after.</param>
    /// <param name="Color">Which colour it is drawn in.</param>
    /// <param name="Size">Which of the baked sizes it is drawn at.</param>
    private sealed record TreeStep(int Action, int View, int Asset, int Color, int Size);

    /// <summary>One step of a run: a screen is opened or left, then an icon is drawn.</summary>
    /// <param name="Screen">Which screen is toggled.</param>
    /// <param name="Asset">Which icon is drawn after.</param>
    /// <param name="Color">Which colour it is drawn in.</param>
    /// <param name="Size">Which of the baked sizes it is drawn at.</param>
    private sealed record Step(int Screen, int Asset, int Color, int Size);
}
