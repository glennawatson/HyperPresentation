// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names the picture area of a <see cref="MediaPlayer"/>, and gives the player its role.</summary>
public static class ElementMediaPlayers
{
    /// <summary>The width of the picture area before the first picture, in pixels.</summary>
    private const int EmptyWidth = 320;

    /// <summary>The height of the picture area before the first picture, in pixels.</summary>
    private const int EmptyHeight = 180;

    /// <summary>Measures a picture area: the size of the picture, or a small box before the first one.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasurePicture(MediaPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return player.VideoSize.IsEmpty ? new(EmptyWidth, EmptyHeight) : new(player.VideoSize.Width, player.VideoSize.Height);
    }

    /// <summary>Gets what a reader watches on a picture area to know when to speak: it changes with the state and not with the clock.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The token, or <see langword="null"/> for any other element.</returns>
    public static object? ValueOf(IElement element) => element is Canvas { Parent: MediaPlayer player } canvas && player.IsPicture(canvas) ? player.Announcement : null;

    /// <summary>Gets what a reader is told of a picture area when it asks: the state in words.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The words, or <see langword="null"/> for any other element.</returns>
    public static string? DescriptionOf(IElement element) => element is Canvas { Parent: MediaPlayer player } canvas && player.IsPicture(canvas) ? player.StateText : null;

    /// <summary>Draws the picture, fitted in the area without stretching, and the keyboard's place.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="player">The player.</param>
    /// <param name="frame">Where and when the area is drawn.</param>
    public static void Paint(IFramePass pass, MediaPlayer player, in CanvasFrame frame)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(player);
        player.OpenWaiting();
        var look = frame.Look;
        if (player.Video?.GetSurface(look.Shapes.Surfaces) is { } surface)
        {
            var place = ElementImages.Fit(frame.Bounds, surface.Width, surface.Height);

            // The fit keeps the picture's shape, so it is smaller in width exactly when it is smaller in height.
            pass.DrawSurface(surface, place, place.Width < surface.Width);
        }

        if (frame.HasKeyboard)
        {
            ShapePainter.Outline(pass, look.Shapes, frame.Bounds, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
        }
    }

    /// <summary>Plays or pauses on a press of the picture.</summary>
    /// <param name="player">The player.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the player used the press.</returns>
    public static bool PointerDown(MediaPlayer player, in PointerInput pointer)
    {
        ArgumentNullException.ThrowIfNull(player);
        return ElementInput.IsUsable(player) && (pointer.Buttons & PointerButtons.Left) != 0 && Press(player);
    }

    /// <summary>Plays, seeks, changes the volume or takes the window full screen with a key.</summary>
    /// <param name="player">The player.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the player used the key.</returns>
    public static bool KeyDown(MediaPlayer player, in KeyInput key)
    {
        ArgumentNullException.ThrowIfNull(player);
        return ElementInput.IsUsable(player) && Key(player, key.Key);
    }

    /// <summary>Lets a player use a key.</summary>
    /// <param name="player">The player.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool Key(MediaPlayer player, Key key)
    {
        var bar = player.Bar;
        switch (key)
        {
            case Core.Input.Key.Space:
            {
                player.Toggle();
                return true;
            }

            case Core.Input.Key.Left or Core.Input.Key.Right or Core.Input.Key.Home or Core.Input.Key.End:
            {
                return bar.CanSeek && Seek(player, key);
            }

            case Core.Input.Key.Up or Core.Input.Key.Down:
            {
                player.Louder(key == Core.Input.Key.Up ? 1 : -1);
                return true;
            }

            case Core.Input.Key.M:
            {
                player.ToggleMute();
                return true;
            }

            case Core.Input.Key.F:
            {
                return ElementChanges.Owner(player) is { Platform: not null } host && ToggleFullScreen(host);
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Seeks as a key says: by a step either way, or to either end.</summary>
    /// <param name="player">The player.</param>
    /// <param name="key">Left, Right, Home or End.</param>
    /// <returns><see langword="true"/>, as the key was used.</returns>
    private static bool Seek(MediaPlayer player, Key key)
    {
        var step = player.Bar.EffectiveStep();
        switch (key)
        {
            case Core.Input.Key.Left:
            {
                player.Step(-step);
                break;
            }

            case Core.Input.Key.Right:
            {
                player.Step(step);
                break;
            }

            case Core.Input.Key.Home:
            {
                player.SeekByUser(TimeSpan.Zero);
                break;
            }

            default:
            {
                player.SeekByUser(player.Duration);
                break;
            }
        }

        return true;
    }

    /// <summary>Takes the window full screen or back.</summary>
    /// <param name="host">The player's host.</param>
    /// <returns><see langword="true"/>, as the key was used.</returns>
    private static bool ToggleFullScreen(ElementHost host)
    {
        host.IsFullScreen = !host.IsFullScreen;
        return true;
    }

    /// <summary>Plays or pauses at a press on the picture.</summary>
    /// <param name="player">The player.</param>
    /// <returns><see langword="true"/>, as the press was used.</returns>
    private static bool Press(MediaPlayer player)
    {
        player.Toggle();
        return true;
    }
}
