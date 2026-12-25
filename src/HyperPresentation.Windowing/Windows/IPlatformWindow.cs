// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A native window owned by one platform layer. The platform layer draws the chrome natively and hosts the app's canvas.</summary>
public interface IPlatformWindow : IDisposable
{
    /// <summary>Gets the size of the drawing area in device pixels.</summary>
    SurfaceSize ClientSize { get; }

    /// <summary>Gets where the top left of the drawing area is on the screen, or the screen's own corner where the window system does not tell a window its place.</summary>
    ScreenPoint ScreenOrigin { get; }

    /// <summary>Gets the operating system's number for the window, such as a window handle, or 0 when it has none. Accessibility bridges find the window by it.</summary>
    long NativeHandle { get; }

    /// <summary>Gets the device pixels per logical pixel, so 2.0 on a doubled display.</summary>
    double Scale { get; }

    /// <summary>Gets what the window's platform tells the controls about itself.</summary>
    PlatformTraits Traits { get; }

    /// <summary>Gets the backend drawing into this window.</summary>
    IRenderBackend Backend { get; }

    /// <summary>Gets the bridge that exposes this window to screen readers and magnifiers.</summary>
    IAccessibilityBridge Accessibility { get; }

    /// <summary>Gets what the system tells the app, or <see langword="null"/> when this window has nothing that hears it. The window owns it.</summary>
    ISystemMonitor? SystemMonitor => null;

    /// <summary>Gets each time part of the window needs drawing again. Every observable of the window publishes on the thread that calls <see cref="PumpEvents"/>.</summary>
    IObservable<RxVoid> Exposed { get; }

    /// <summary>Gets the drawing area's new size in device pixels, each time it changes.</summary>
    IObservable<SurfaceSize> Resized { get; }

    /// <summary>Gets each time the user asks to close the window.</summary>
    IObservable<RxVoid> CloseRequested { get; }

    /// <summary>Gets the states the window is in, such as active, maximised or hidden, each time they change.</summary>
    IObservable<WindowStates> StateChanged { get; }

    /// <summary>
    /// Gets the drawing area's size each time the window is rebuilt on a new connection to its display server. <see cref="Backend"/> and
    /// <see cref="NativeHandle"/> have new values by then, so make again whatever was made with the old ones before returning. The old
    /// ones are released after it.
    /// </summary>
    IObservable<SurfaceSize> Reconnected { get; }

    /// <summary>Gets each time a display is added, removed or rearranged.</summary>
    IObservable<RxVoid> DisplaysChanged { get; }

    /// <summary>Gets each key that goes down, and again while it repeats.</summary>
    IObservable<KeyInput> KeyDown { get; }

    /// <summary>Gets each key that comes up.</summary>
    IObservable<KeyInput> KeyUp { get; }

    /// <summary>Gets each character typed. It follows the key down that made it.</summary>
    IObservable<TypedCharacter> TextInput { get; }

    /// <summary>Gets each pointer button that goes down.</summary>
    IObservable<PointerInput> PointerDown { get; }

    /// <summary>Gets each pointer button that comes up.</summary>
    IObservable<PointerInput> PointerUp { get; }

    /// <summary>Gets each move of the pointer.</summary>
    IObservable<PointerInput> PointerMoved { get; }

    /// <summary>
    /// Gets each press that ended without the button coming up, as when the window was rebuilt while it was held. Let go without acting
    /// on the press.
    /// </summary>
    IObservable<PointerInput> PointerCancelled { get; }

    /// <summary>Gets each time the pointer leaves the drawing area.</summary>
    IObservable<RxVoid> PointerLeft { get; }

    /// <summary>Gets each turn of the wheel, and each scroll of a touchpad.</summary>
    IObservable<ScrollInput> Scrolled { get; }

    /// <summary>Gets the text an input method takes away beside the cursor. Any text typed with it follows.</summary>
    IObservable<SurroundingDeletion> SurroundingDeleted { get; }

    /// <summary>Gets the text an input method selects, which what it types next replaces.</summary>
    IObservable<SurroundingSelection> SurroundingSelected { get; }

    /// <summary>
    /// Gets the files the user dropped on the window, one list for each drop, published on the thread that calls <see cref="PumpEvents"/>.
    /// A window whose system does not tell it about drops publishes none.
    /// </summary>
    IObservable<string[]> FileDrops => ImmutableNeverSignal<string[]>.Instance;

    /// <summary>
    /// Gets the files the user dropped on the window with the place they let go, one value for each drop, published on the thread that calls
    /// <see cref="PumpEvents"/>. Each drop is also published on <see cref="FileDrops"/>. A window whose system does not tell it about drops
    /// publishes none.
    /// </summary>
    IObservable<DroppedFiles> Drops => ImmutableNeverSignal<DroppedFiles>.Instance;

    /// <summary>
    /// Gets each move the person makes to another place in the app through the system: a page's Back and Forward, an address they
    /// type, and a link they open. The value is the place, as the app named it to <see cref="SetPlace"/>, or empty for the app's
    /// start. Published on the thread that calls <see cref="PumpEvents"/>. A desktop window publishes none.
    /// </summary>
    IObservable<string> PlaceChanged => ImmutableNeverSignal<string>.Instance;

    /// <summary>Gets the text an input method is building, for text input in languages that need a composition step. A window whose system has no input method publishes none.</summary>
    /// <remarks>
    /// Planned sources: Wayland <c>zwp_text_input_v3</c> (preedit_string, commit_string and done events), X11 XIM and XIC with <c>XFilterEvent</c>,
    /// Windows <c>WM_IME_COMPOSITION</c> and macOS <c>NSTextInputClient</c>. No platform layer publishes it yet.
    /// </remarks>
    IObservable<TextComposition> Compositions => ImmutableNeverSignal<TextComposition>.Instance;

    /// <summary>
    /// Gets each time the system has given the window something to read, for a window that cannot wait inside <see cref="PumpEvents"/>
    /// because its system calls the program instead, as a browser page does. Whoever runs the window answers each one with
    /// <c>PumpEvents(0)</c>. It is <see langword="null"/> for a window a loop pumps, which is every desktop window.
    /// </summary>
    IObservable<RxVoid>? Turns => null;

    /// <summary>
    /// Gets the place in the app the system says the window shows: the part of a page's address after its <c>#</c>, which is how a
    /// link opens the app at a place. Empty at the app's start, and for every desktop window.
    /// </summary>
    string Place => string.Empty;

    /// <summary>Gets a value indicating whether the window is maximised: made as big as the screen allows while keeping its frame.</summary>
    bool IsMaximized => false;

    /// <summary>Gets a value indicating whether the window fills the screen with nothing round it. A change is reported on <see cref="StateChanged"/>.</summary>
    bool IsFullScreen => false;

    /// <summary>
    /// Gets a value indicating whether the window is the one the user is working in, which gets the keyboard. A change is reported on
    /// <see cref="StateChanged"/>.
    /// </summary>
    bool IsActive => false;

    /// <summary>
    /// Gets a value indicating whether the system draws the window's title bar and frame. Where it does not, as on a Wayland
    /// compositor that leaves them to the application, the app draws its own buttons and moves and sizes the window itself.
    /// </summary>
    bool HasSystemFrame => true;

    /// <summary>Opens the system file chooser.</summary>
    /// <param name="request">The selection requested.</param>
    /// <returns>The selected paths, empty on cancellation, or null when this platform layer has no desktop chooser.</returns>
    IObservable<string[]>? PickPaths(FilePickerRequest request) => null;

    /// <summary>Shows the system's message box over the window, where the platform has one.</summary>
    /// <param name="request">The message.</param>
    /// <returns>The button the user chose, or null when this platform layer has no system message box and the app draws its own.</returns>
    IObservable<MessageResult>? ShowMessage(MessageRequest request) => null;

    /// <summary>Shows the system's colour chooser over the window, where the platform has a modal one.</summary>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as opaque ARGB, nothing on cancellation, or null when this platform layer has no modal colour chooser.</returns>
    IObservable<uint>? PickColor(uint initial) => null;

    /// <summary>Sets the window title.</summary>
    /// <param name="title">The title.</param>
    void SetTitle(string title);

    /// <summary>Makes the window fill the screen with nothing round it, or puts it back as it was.</summary>
    /// <param name="on"><see langword="true"/> to fill the screen, <see langword="false"/> to go back.</param>
    void SetFullScreen(bool on);

    /// <summary>
    /// Brings the window to the front and asks for the keyboard, as when a second launch hands its files to this window. A system that
    /// does not let a program take the front, such as a Wayland compositor without an activation token, may only mark the window.
    /// </summary>
    void Raise()
    {
        // A window that cannot take the front leaves it to the user.
    }

    /// <summary>
    /// Brings the window to the front with the token a launcher gave another program, as when a second launch hands its files and its token
    /// to this window. On Wayland the compositor brings a window forward only for such a token; elsewhere there are none and this is the
    /// same as <see cref="Raise()"/>.
    /// </summary>
    /// <param name="activationToken">The token, such as the second launch's <c>XDG_ACTIVATION_TOKEN</c>, or empty for none.</param>
    void Raise(string activationToken) => Raise();

    /// <summary>
    /// Asks for the drawing area to be a size, in logical units before the display scale, as when the window opens at the size it had when
    /// it was last closed. A system that sizes the window itself may keep its own size.
    /// </summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    void SetSize(int width, int height)
    {
        // A window the system sizes keeps the size it was given.
    }

    /// <summary>Maximises the window, or puts it back to the size it had. A system that keeps its own windows' sizes may ignore it.</summary>
    /// <param name="on"><see langword="true"/> to maximise.</param>
    void SetMaximized(bool on)
    {
        // A window the system sizes keeps the size it was given.
    }

    /// <summary>Starts moving the window with the pointer, from the press that is being handled. Only a window without a system frame needs it.</summary>
    void BeginMove()
    {
        // A window with a system frame is moved by its title bar.
    }

    /// <summary>Starts sizing the window with the pointer, from the press that is being handled. Only a window without a system frame needs it.</summary>
    /// <param name="edges">The edges the pointer drags.</param>
    void BeginResize(WindowEdges edges)
    {
        // A window with a system frame is sized by its border.
    }

    /// <summary>Puts the window away to the task bar or dock.</summary>
    void Minimize()
    {
        // A window with a system frame is minimised by its title bar.
    }

    /// <summary>Asks to close the window as the system's own close button does, so unsaved work is asked about first.</summary>
    void AskToClose()
    {
        // A window with a system frame is closed by its title bar.
    }

    /// <summary>
    /// Tells the system that the close it just asked for through <see cref="CloseRequested"/> was refused, such as for unsaved work.
    /// A page's browser then asks the person whether to leave, in its own words. A desktop window simply stays open.
    /// </summary>
    void CloseRefused()
    {
        // A desktop window stays open unless it is closed.
    }

    /// <summary>
    /// Tells the system the app moved to a place, so the system's own Back returns to the place before. The same place again adds
    /// nothing. It does nothing for a window whose system keeps no place, which is every desktop window.
    /// </summary>
    /// <param name="place">The place, as the app names it, or empty for the app's start.</param>
    void SetPlace(string place)
    {
        // A desktop window has no address and no Back of its system's.
    }

    /// <summary>Sets the pointer shape over the canvas.</summary>
    /// <param name="cursor">The shape.</param>
    void SetCursor(PointerCursor cursor);

    /// <summary>Puts text on the system clipboard, in place of what was there, so it can be pasted into another application.</summary>
    /// <param name="text">The text.</param>
    void SetClipboardText(string text);

    /// <summary>Reads the text on the system clipboard, to paste it into a text box.</summary>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds no text or does not answer in time.</returns>
    string? GetClipboardText();

    /// <summary>Tells the input method where the text cursor is, so its candidate window appears beside it. The default does nothing.</summary>
    /// <param name="area">The text cursor's rectangle in the drawing area, in device pixels.</param>
    void SetTextInputArea(in TextInputArea area)
    {
        // A window with no input method has no candidate window to place.
    }

    /// <summary>
    /// Tells the input method that a control that takes text has the focus, or that what it was told about it has changed. Call it again
    /// for each change; call <see cref="StopTextInput"/> before naming another control. The default only places the candidate window.
    /// </summary>
    /// <param name="state">The control's caret, purpose and hints.</param>
    void StartTextInput(in TextInputState state) => SetTextInputArea(state.Caret);

    /// <summary>Tells the input method that no control takes text any more. The default does nothing.</summary>
    void StopTextInput()
    {
        // A window whose input method is always on has nothing to switch off.
    }

    /// <summary>Puts files on the system clipboard, in place of what was there, so they can be pasted into a file manager. The default does nothing.</summary>
    /// <param name="paths">The paths of the files.</param>
    /// <returns><see langword="true"/> when the window put the files on the clipboard.</returns>
    bool SetClipboardFiles(string[] paths) => false;

    /// <summary>Reads the files on the system clipboard. The default finds none.</summary>
    /// <returns>The paths, or <see langword="null"/> when the clipboard holds no files or the window cannot read them.</returns>
    string[]? GetClipboardFiles() => null;

    /// <summary>Puts a picture on the system clipboard, in place of what was there. The default does nothing.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="cancellationToken">Cancels encoding the picture.</param>
    /// <returns><see langword="true"/> when the window put the picture on the clipboard.</returns>
    bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken) => false;

    /// <summary>Reads the picture on the system clipboard. The default finds none.</summary>
    /// <param name="cancellationToken">Cancels decoding the picture.</param>
    /// <returns>The picture, or <see langword="null"/> when the clipboard holds none or the window cannot read it.</returns>
    ClipboardImage? GetClipboardImage(CancellationToken cancellationToken) => null;

    /// <summary>Starts dragging files out of the window, to drop them on another application; call it while the pointer's left button is held. The default does nothing.</summary>
    /// <param name="paths">The paths of the files.</param>
    /// <returns><see langword="true"/> when the drag started.</returns>
    bool StartFileDrag(string[] paths) => false;

    /// <summary>Asks for the canvas to be drawn on the next frame. Safe to call from any thread, as tiles finishing on render threads do.</summary>
    void RequestFrame();

    /// <summary>
    /// Makes a waiting <see cref="PumpEvents"/> return, so work queued from another thread runs. It and <see cref="RequestFrame"/> are the
    /// only members safe to call from any thread.
    /// </summary>
    void Wake();

    /// <summary>Reads what the system has for the window and publishes each thing on its observable.</summary>
    /// <param name="timeoutMilliseconds">The longest to wait for the first event, or 0 to only read what is queued. A platform layer may return sooner.</param>
    void PumpEvents(int timeoutMilliseconds);

    /// <summary>Shows the window.</summary>
    void Show();

    /// <summary>Closes the window.</summary>
    void Close();
}
