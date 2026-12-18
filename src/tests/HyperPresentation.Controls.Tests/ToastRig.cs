// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>A host with one button under a hand-driven clock, in which a toast with an action is shown, drawn and driven by pointer and keys.</summary>
internal sealed class ToastRig : IObserver<RxVoid>, IDisposable
{
    /// <summary>The words the toast says.</summary>
    internal const string Text = "Deleted 3 files";

    /// <summary>The label of the toast's action.</summary>
    internal const string ActionText = "Undo";

    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 400;

    /// <summary>The held subscription to the action's signal.</summary>
    private IDisposable? _watch;

    /// <summary>Initializes a new instance of the <see cref="ToastRig"/> class.</summary>
    internal ToastRig()
    {
        Frame = new(Width, Height);
        Other = new() { Text = "Other" };
        var column = new Column();
        column.Add(Other);
        Host = Laid(Frame, column, Width, Height);
        Host.Time = Clock;
    }

    /// <summary>Gets the frame.</summary>
    internal CpuFrame Frame { get; }

    /// <summary>Gets the host.</summary>
    internal ElementHost Host { get; }

    /// <summary>Gets the clock the toast runs by.</summary>
    internal HandClock Clock { get; } = new();

    /// <summary>Gets a button in the window the keyboard can be on.</summary>
    internal Button Other { get; }

    /// <summary>Gets the toast's action button, or <see langword="null"/> when no toast with an action is shown.</summary>
    internal Button? Action => Host.Toast?.Action;

    /// <summary>Gets how many times the action was pressed, as told by the signal <see cref="Show"/> subscribed to.</summary>
    internal int Presses { get; private set; }

    /// <summary>Gets a value indicating whether the action's signal completed.</summary>
    internal bool Completed { get; private set; }

    /// <summary>Gets the x of the middle of the toast's action.</summary>
    internal double ActionX => Action is { } action ? action.Bounds.X + (action.Bounds.Width / (1 + 1)) : -1;

    /// <summary>Gets the y of the middle of the toast's action.</summary>
    internal double ActionY => Action is { } action ? action.Bounds.Y + (action.Bounds.Height / (1 + 1)) : -1;

    /// <summary>Gets the x of a point on the other button, away from the toast.</summary>
    internal double OtherX => Other.Bounds.X + 1;

    /// <summary>Gets the y of a point on the other button, away from the toast.</summary>
    internal double OtherY => Other.Bounds.Y + 1;

    /// <summary>Gets the x of a point on the toast that is not its action.</summary>
    internal double TextX => Host.Toast?.Region is { } region ? region.Bounds.X + 1 : -1;

    /// <summary>Gets the y of a point on the toast that is not its action.</summary>
    internal double TextY => Host.Toast?.Region is { } region ? region.Bounds.Y + (region.Bounds.Height / (1 + 1)) : -1;

    /// <inheritdoc/>
    public void Dispose()
    {
        Host.Dispose();
        _watch?.Dispose();
        Frame.Dispose();
    }

    /// <inheritdoc/>
    public void OnNext(RxVoid value) => Presses++;

    /// <inheritdoc/>
    public void OnCompleted() => Completed = true;

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
    }

    /// <summary>Gets the toast's action button, which a test needs to be there.</summary>
    /// <returns>The button.</returns>
    /// <exception cref="InvalidOperationException">No toast with an action is shown.</exception>
    internal Button RequireAction() => Action ?? throw new InvalidOperationException("No toast with an action is shown.");

    /// <summary>Shows the toast with its action and draws a frame so the action has a place.</summary>
    internal void Show()
    {
        _watch?.Dispose();
        Completed = false;
        Presses = 0;
        _watch = Host.ShowToast(Text, InfoKind.Success, ActionText).Subscribe(this);
        Draw();
    }

    /// <summary>Draws a frame.</summary>
    internal void Draw() => Paint(Frame, Host);

    /// <summary>Moves the pointer.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the toast used the move.</returns>
    internal bool Move(double x, double y) => ElementInput.Handle(Host, new(WindowEventKind.PointerMoved, (int)x, (int)y, 0, 0));

    /// <summary>Presses the left button.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the press was used.</returns>
    internal bool Down(double x, double y) => ElementInput.Handle(Host, new(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Left, 0));

    /// <summary>Lets go of the left button.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the release was used.</returns>
    internal bool Up(double x, double y) => ElementInput.Handle(Host, new(WindowEventKind.PointerUp, (int)x, (int)y, (uint)PointerButtons.Left, 0));

    /// <summary>Takes the pointer out of the window.</summary>
    /// <returns>Whether anything used the event.</returns>
    internal bool Leave() => ElementInput.Handle(Host, new(WindowEventKind.PointerLeft, 0, 0, 0, 0));
}
