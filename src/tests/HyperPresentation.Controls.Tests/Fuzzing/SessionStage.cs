// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A running window of a session and what the app keeps of it.</summary>
internal sealed class SessionStage
{
    /// <summary>The side of a canvas's scroll extent, larger than any window.</summary>
    private const int Extent = 4000;

    /// <summary>The ways of using the video.</summary>
    private const int VideoWays = 4;

    /// <summary>Initializes a new instance of the <see cref="SessionStage"/> class.</summary>
    /// <param name="window">The window.</param>
    /// <param name="elements">The elements generated.</param>
    /// <param name="column">The column the window shows.</param>
    /// <param name="film">The path of a video.</param>
    /// <param name="screen">The view the video is shown in.</param>
    internal SessionStage(FakeWindow window, IElement[] elements, Column column, string film, ImageView screen)
    {
        Screen = screen;
        Window = window;
        Elements = elements;
        Column = column;
        Film = film;
    }

    /// <summary>Gets the window.</summary>
    internal FakeWindow Window { get; }

    /// <summary>Gets the elements generated.</summary>
    internal IElement[] Elements { get; }

    /// <summary>Gets the column the window shows.</summary>
    internal Column Column { get; }

    /// <summary>Gets the path of a video.</summary>
    internal string Film { get; }

    /// <summary>Gets the app's layers.</summary>
    internal required HostSteps Layers { get; init; }

    /// <summary>Gets the view the video is shown in.</summary>
    internal ImageView Screen { get; }

    /// <summary>Gets the videos started.</summary>
    internal List<Task> Playing { get; } = [];

    /// <summary>Adds the canvas the app asks for.</summary>
    /// <param name="column">The column.</param>
    /// <param name="canvas">The canvas: none, one, or one that scrolls.</param>
    internal static void AddCanvas(Column column, int canvas)
    {
        if (canvas == 0)
        {
            return;
        }

        var added = new Canvas { Content = new RecordingCanvasContent { Takes = canvas > 1 }, Cursor = PointerCursor.Hand, IsFocusable = true };
        column.Add(added);
        if (canvas > 1)
        {
            added.SetScrollExtent(new(Extent, Extent));
        }
    }

    /// <summary>Shows the window the way the app asks.</summary>
    /// <param name="bound">How: on its own, bound to a view model, or with a binding that fails.</param>
    /// <param name="look">The window's look.</param>
    /// <returns>The running tree.</returns>
    internal UiWindow Open(int bound, UiWindowOptions look)
    {
        if (bound == 0)
        {
            return UiWindow.Attach(Window, Column, look);
        }

        try
        {
            return UiWindow.Show(Window, new View(Column, bound > 1), 0, look, null);
        }
        catch (InvalidOperationException)
        {
            return UiWindow.Attach(Window, new Column(), look);
        }
    }

    /// <summary>Plays, stops or moves the video.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="way">How.</param>
    internal void Video(UiWindow ui, int way)
    {
        switch (way % VideoWays)
        {
            case 0:
            {
                Refusals.Allow(() => Playing.Add(ui.PlayVideoAsync(Screen, Film, CancellationToken.None)));
                break;
            }

            case 1:
            {
                Screen.ReleaseVideo();
                break;
            }

            case 1 + 1:
            {
                _ = Column.Remove(Screen);
                break;
            }

            default:
            {
                Refusals.Allow(() => Column.Add(Screen));
                break;
            }
        }
    }

    /// <summary>Waits for every video started to end.</summary>
    /// <returns>A task for the videos.</returns>
    internal async Task FinishAsync()
    {
        foreach (var video in Playing)
        {
            try
            {
                await video;
            }
            catch (OperationCanceledException)
            {
                // The window stopped it.
            }
        }
    }

    /// <summary>A view over a column that binds to nothing, or fails to bind.</summary>
    /// <param name="root">The column.</param>
    /// <param name="fails">Whether binding fails.</param>
    private sealed class View(Column root, bool fails) : IView<int>
    {
        /// <inheritdoc/>
        public IElement Root => root;

        /// <inheritdoc/>
        public IDisposable Bind(int viewModel, ILogger logger) =>
            fails ? throw new InvalidOperationException("The view model is not ready.") : new SingleDisposable();
    }
}
