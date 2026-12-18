// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Draws icons through any run of draws, resizes, scale changes, colour and theme changes, lost devices and reopened screens, and checks that
/// after every draw the pixels are exactly those of a fresh render by a window that never saw the others, and that a lost device leaves
/// nothing of the old one behind.
/// </summary>
public sealed class IconStalenessFuzzTests
{
    /// <summary>The most steps one run takes.</summary>
    private const int MostSteps = 40;

    /// <summary>The largest side an icon is drawn at before the scale, so that it fits the smallest frame at the largest scale.</summary>
    private const int MostSide = 24;

    /// <summary>The kinds of change a run makes.</summary>
    private enum ChangeKind
    {
        /// <summary>The icon is drawn.</summary>
        Draw = 0,

        /// <summary>The window changes size.</summary>
        Resize = 1,

        /// <summary>The scale of the screen changes.</summary>
        Scale = 2,

        /// <summary>The control's colour changes.</summary>
        Color = 3,

        /// <summary>The theme changes.</summary>
        Theme = 4,

        /// <summary>The device is lost and made again.</summary>
        DeviceLoss = 5,

        /// <summary>The screen is left and opened again.</summary>
        Reopen = 6,
    }

    /// <summary>Fuzzes draws between every kind of change against a fresh render.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRunOfChanges_DrawsWhatAFreshWindowDraws()
    {
        var changes = Gen.Select(
            Gen.Enum<ChangeKind>(),
            Gen.Int[0, 1],
            Gen.Int[1, MostSide],
            Gen.Int[0, BakedSamples.Colors.Length - 1],
            static (kind, which, side, color) => new Change(kind, which, side, color));
        changes.Array[1, MostSteps].Sample(
            static steps =>
            {
                var window = new Window();
                try
                {
                    foreach (var change in steps)
                    {
                        window.Take(change);
                    }
                }
                finally
                {
                    window.Close();
                }

                if (window.Failure is { } failure)
                {
                    throw new InvalidOperationException(failure);
                }
            },
            iter: FuzzCounts.CostlyIterations);
    }

    /// <summary>A window with its own icons, as a run of changes sees it.</summary>
    private sealed class Window
    {
        /// <summary>The side of the frame before a resize.</summary>
        private const int Frame = 48;

        /// <summary>The number of themes.</summary>
        private const int Themes = 2;

        /// <summary>The names of the icons of the screen.</summary>
        private static readonly string[] Names = ["mark", "art"];

        /// <summary>The set of icons.</summary>
        private readonly IconSet _set;

        /// <summary>The frame, which a lost device replaces.</summary>
        private CpuFrame _frame = new(Frame, Frame);

        /// <summary>The hold on the screen's icons, or <see langword="null"/> while the screen is not open.</summary>
        private IconLease? _lease;

        /// <summary>The colour set the theme chooses from.</summary>
        private int _theme;

        /// <summary>The scale of the screen.</summary>
        private int _scale = 1;

        /// <summary>The colour the controls draw in.</summary>
        private int _color;

        /// <summary>Initializes a new instance of the <see cref="Window"/> class.</summary>
        internal Window()
        {
            _set = new(BakeTarget.Vulkan, _frame.Shapes);
            _lease = _set.Open(Screen());
        }

        /// <summary>Gets what went wrong, or <see langword="null"/>.</summary>
        internal string? Failure { get; private set; }

        /// <summary>Makes one change.</summary>
        /// <param name="change">The change.</param>
        internal void Take(Change change)
        {
            switch (change.Kind)
            {
                case ChangeKind.Resize:
                {
                    _frame.Backend.Resize(new(Frame + change.Side, Frame + change.Which));
                    break;
                }

                case ChangeKind.Scale:
                {
                    _scale = change.Which + 1;
                    break;
                }

                case ChangeKind.Color:
                {
                    _color = change.Color;
                    break;
                }

                case ChangeKind.Theme:
                {
                    _theme = (_theme + 1) % Themes;
                    break;
                }

                case ChangeKind.DeviceLoss:
                {
                    Lose();
                    break;
                }

                case ChangeKind.Reopen:
                {
                    Reopen();
                    break;
                }

                default:
                {
                    Draw(Names[change.Which], change.Side * _scale, BakedSamples.Colors[(_color + _theme) % BakedSamples.Colors.Length]);
                    break;
                }
            }
        }

        /// <summary>Lets the window go, and checks that nothing is held.</summary>
        internal void Close()
        {
            _lease?.Dispose();
            var shapes = _frame.Shapes;
            _set.Dispose();
            _frame.Dispose();
            Expect(_set.Count == 0 && _set.HeldBytes == 0 && shapes.IconCount == 0, "A window that was disposed still held something.");
        }

        /// <summary>Makes the screen of the two icons.</summary>
        /// <returns>The screen.</returns>
        private static BakedScreen Screen() =>
            BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new("mark", BakedSamples.SquareMask(BakeTarget.Vulkan)), new("art", BakedSamples.RedPicture(BakeTarget.Vulkan))]);

        /// <summary>Draws an icon into a frame and reads the pixels of the square.</summary>
        /// <param name="frame">The frame.</param>
        /// <param name="set">The set the icon is in.</param>
        /// <param name="name">The icon's name.</param>
        /// <param name="side">The side to draw at.</param>
        /// <param name="argb">The colour.</param>
        /// <returns>The pixels of the square, as 0xAARRGGBB.</returns>
        private static uint[] Render(CpuFrame frame, IconSet set, string name, int side, uint argb)
        {
            var look = TestLook.For(frame.Shapes) with { Icons = set };
            using (var pass = frame.Backend.BeginFrame())
            {
                pass.Clear(0);
                _ = IconPainter.Draw(pass, look, IconPainter.Find(look, name), new(0, 0, side, side), argb);
            }

            var pixels = new uint[side * side];
            for (var y = 0; y < side; y++)
            {
                for (var x = 0; x < side; x++)
                {
                    pixels[(y * side) + x] = frame.Pixel(x, y);
                }
            }

            return pixels;
        }

        /// <summary>Leaves the screen, checks that nothing of it is held, and opens it again.</summary>
        private void Reopen()
        {
            _lease?.Dispose();
            _lease = null;
            Expect(_set.Count == 0 && _set.SurfaceCount == 0 && _set.HeldBytes == 0, "A screen that left held icons.");
            _lease = _set.Open(Screen());
        }

        /// <summary>Draws an icon in this window and in a fresh one, and compares the pixels.</summary>
        /// <param name="name">The icon's name.</param>
        /// <param name="side">The side to draw at.</param>
        /// <param name="argb">The colour.</param>
        private void Draw(string name, int side, uint argb)
        {
            if (_lease is null)
            {
                return;
            }

            var live = Render(_frame, _set, name, side, argb);
            using var fresh = new CpuFrame(_frame.Backend.Size.Width, _frame.Backend.Size.Height);
            using var other = new IconSet(BakeTarget.Vulkan, fresh.Shapes);
            using var lease = other.Open(Screen());
            Expect(live.AsSpan().SequenceEqual(Render(fresh, other, name, side, argb)), $"{name} at {side} px in {argb:X8} is not what a fresh window draws.");
        }

        /// <summary>Loses the device: the frame and its cache go, new ones take their place, and the old cache must hold nothing.</summary>
        private void Lose()
        {
            var old = _frame;
            var shapes = old.Shapes;
            _frame = new(old.Backend.Size.Width, old.Backend.Size.Height);
            _set.UseShapes(_frame.Shapes);
            old.Dispose();
            Expect(shapes.Count == 0 && shapes.IconCount == 0, "The device that was lost still holds surfaces.");
        }

        /// <summary>Records the first thing that went wrong.</summary>
        /// <param name="holds">Whether what should hold does.</param>
        /// <param name="message">What went wrong.</param>
        private void Expect(bool holds, string message)
        {
            if (!holds)
            {
                Failure ??= message;
            }
        }
    }

    /// <summary>One change of a run.</summary>
    /// <param name="Kind">What changes.</param>
    /// <param name="Which">Which icon, or which of two sizes.</param>
    /// <param name="Side">How big, in pixels.</param>
    /// <param name="Color">Which colour.</param>
    private sealed record Change(ChangeKind Kind, int Which, int Side, int Color);
}
