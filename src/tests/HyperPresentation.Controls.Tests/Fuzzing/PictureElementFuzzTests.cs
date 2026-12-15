// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Shows generated pictures in tiles and image views, with frames from a source and any input.</summary>
public sealed class PictureElementFuzzTests
{
    /// <summary>The most pictures.</summary>
    private const int MostPictures = 8;

    /// <summary>The largest side of a picture.</summary>
    private const int MostSide = 48;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 24;

    /// <summary>The narrowest window.</summary>
    private const int Narrowest = 1;

    /// <summary>The widest window.</summary>
    private const int Widest = 360;

    /// <summary>The height of the window.</summary>
    private const int Height = 320;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 11;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>The keys that move tiles.</summary>
    private static readonly Key[] Keys = [Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.PageUp, Key.PageDown, Key.Enter, Key.Space, Key.A];

    /// <summary>Gets a picture: its sides and whether all its bytes are there.</summary>
    private static Gen<Picture> Pictures { get; } = Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide], Gen.Bool, static (width, height, whole) => new Picture(width, height, whole));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any run over any pictures keeps the chosen tile one of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPictures_ThroughAnySteps_KeepTheChoiceInRange()
    {
        var checkedCases = 0;
        Gen.Select(Pictures.Array[0, MostPictures], Steps.Array[1, MostSteps], Gen.Int[Narrowest, Widest], Gen.Int[0, MostSide]).Sample(
            (pictures, steps, width, side) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(Array.ConvertAll(pictures, Make), steps, width, side);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes a picture.</summary>
    /// <param name="picture">What was generated.</param>
    /// <returns>The picture, or none when it has no sides.</returns>
    private static ImagePixels? Make(Picture picture)
    {
        if (picture.Width == 0 || picture.Height == 0)
        {
            return null;
        }

        var bytes = new byte[picture.Width * picture.Height * sizeof(uint)];
        Array.Fill(bytes, byte.MaxValue);
        return new(picture.Width, picture.Height, picture.Whole ? bytes : bytes.AsMemory(0, bytes.Length / (1 + 1)));
    }

    /// <summary>Takes steps against a window of tiles and an image.</summary>
    /// <param name="pictures">The pictures.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="side">The side of a tile.</param>
    /// <returns><see langword="true"/> when the chosen tile stayed in range.</returns>
    private static bool Run(ImagePixels?[] pictures, Step[] steps, int width, int side)
    {
        using var column = new Column();
        var tiles = new TileView { Tiles = [.. pictures.Select(static (picture, index) => new Tile(new('t', index), picture))], TileSize = side };
        var image = new ImageView { Description = "A picture" };
        column.Add(tiles);
        column.Add(image);
        using var driver = new ElementDriver(column, width, Height);
        driver.Paint();
        var inRange = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(driver, tiles, image, pictures, step));
            driver.Paint();
            inRange &= tiles.SelectedIndex < Math.Max(1, tiles.Tiles.Count);
        }

        return inRange;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="tiles">The tiles.</param>
    /// <param name="image">The image view.</param>
    /// <param name="pictures">The pictures.</param>
    /// <param name="step">The step.</param>
    private static void Take(ElementDriver driver, TileView tiles, ImageView image, ImagePixels?[] pictures, Step step)
    {
        var x = (int)(tiles.Bounds.X + (tiles.Bounds.Width * step.First / Choices));
        var y = (int)(tiles.Bounds.Y + (tiles.Bounds.Height * step.Second / Choices));
        switch (step.Kind)
        {
            case 0:
            {
                driver.ClickAt(x, y);
                break;
            }

            case 1:
            {
                _ = driver.Move(x, y);
                break;
            }

            case 1 + 1:
            {
                _ = driver.Send(WindowEventKind.Scrolled, x, y, unchecked((uint)(((step.Second % Kinds) - (Kinds / (1 + 1))) * WindowEvent.ScrollNotch)), KeyModifiers.None);
                break;
            }

            case 1 + 1 + 1:
            {
                driver.Host.Focus(tiles);
                _ = driver.Key(Keys[step.Second % Keys.Length]);
                break;
            }

            default:
            {
                Change(driver, tiles, image, pictures, step);
                break;
            }
        }
    }

    /// <summary>Changes what is shown, as an app does.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="tiles">The tiles.</param>
    /// <param name="image">The image view.</param>
    /// <param name="pictures">The pictures.</param>
    /// <param name="step">The step.</param>
    private static void Change(ElementDriver driver, TileView tiles, ImageView image, ImagePixels?[] pictures, Step step)
    {
        var picture = pictures.Length == 0 ? null : pictures[step.Second % pictures.Length];
        switch (step.Kind)
        {
            case Kinds - 1:
            {
                image.Image = picture;
                image.IsEnabled = step.First % Kinds != 0;
                break;
            }

            case Kinds - (1 + 1):
            {
                image.Frames = step.First % Kinds == 0 ? null : new FuzzFrames(step.First % MostSide, step.Second % MostSide);
                image.FrameVersion = step.Second;
                break;
            }

            case Kinds - (1 + 1 + 1):
            {
                tiles.Tiles = [.. tiles.Tiles.Take(step.Second % (MostPictures + 1))];
                break;
            }

            case Kinds - (1 + 1 + 1 + 1):
            {
                tiles.Choose(step.Second - 1);
                tiles.ChooseRow(step.First % MostPictures);
                tiles.ActivateRow();
                break;
            }

            case Kinds - (1 + 1 + 1 + 1 + 1):
            {
                image.ReleaseVideo();
                driver.Resize(1 + step.First, Height);
                break;
            }

            default:
            {
                image.Description = step.Second % Kinds == 0 ? null! : tiles.Tiles.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                driver.Host.Look = driver.Host.Look with { Shapes = new(new CpuSurfaceFactory()) };
                break;
            }
        }
    }

    /// <summary>A source of white frames of any size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private sealed class FuzzFrames(int width, int height) : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => width;

        /// <inheritdoc/>
        public int FrameHeight => height;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination)
        {
            destination.Fill(byte.MaxValue);
            return true;
        }
    }

    /// <summary>A generated picture.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Whole">Whether all its bytes are there.</param>
    private sealed record Picture(int Width, int Height, bool Whole);

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a place across.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
