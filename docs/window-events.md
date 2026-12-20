# Follow a window's events

Every event is an `IObservable<T>`. Subscribe to the ones you want, and filter, join and time them with the operators of [ReactiveUI.Primitives](https://github.com/reactiveui/Primitives).

```csharp
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

using var drawing = window.Exposed.SubscribeSafe(_ => Draw(window));
using var sizing = window.Resized.SubscribeSafe(size => Arrange(size));
using var keys = window.KeyDown
    .Where(static key => key.Key == Key.Escape)
    .SubscribeSafe(_ => window.AskToClose());
```

Dispose a subscription to stop. The streams end by themselves when the window closes. They run on the window's thread, so you can change controls in them.

## The window

These are on `IPlatformWindow`. With controls, reach them through `UiWindow.Platform`.

| Stream | Gives |
| --- | --- |
| `Exposed` | A frame needs drawing |
| `Resized` | `SurfaceSize`: the new size in device pixels |
| `CloseRequested` | The person asks to close the window |
| `StateChanged` | `WindowStates`: active, maximised, full screen or hidden |
| `DisplaysChanged` | A display was added, removed or moved |
| `Reconnected` | `SurfaceSize`: the window was rebuilt after its display server went away |

## The keyboard and the pointer

| Stream | Gives |
| --- | --- |
| `KeyDown`, `KeyUp` | `KeyInput`: the key, and the modifiers held |
| `TextInput` | `TypedCharacter`: one character typed, and the modifiers held |
| `PointerDown`, `PointerUp`, `PointerMoved` | `PointerInput`: the place, the buttons and the modifiers held |
| `PointerCancelled` | `PointerInput`: the press ended without a release |
| `PointerLeft` | The pointer left the drawing area |
| `Scrolled` | `ScrollInput`: notches across and down. A touchpad gives parts of one. |

Use `KeyDown` for shortcuts and `TextInput` for typing. The letter a key makes depends on the keyboard layout.

`Drops` gives the files people drop on the window. `Compositions`, `SurroundingDeleted` and `SurroundingSelected` are for input methods, which your own text editor needs for languages such as Japanese.

## Windows with controls

`UiWindow` draws, sizes and closes by itself. It has streams for what is left. In this example, `ui` is the `UiWindow`:

| Stream | Gives |
| --- | --- |
| `CloseRequested` | `QuitRequest`: set `Cancel` to keep the window open |
| `ActiveChanged`, `HiddenChanged` | Whether the window has the keyboard, or cannot be seen |
| `ScaleChanged` | The new scale |
| `PreferencesChanged` | `SystemPreferences`: theme, contrast, motion, text size, language and power saving |
| `Suspending`, `Resumed` | The computer sleeps, or wakes |
| `SessionEnding` | `SystemNotice`: set `Cancel` to ask the session not to end |

```csharp
using var closing = ui.CloseRequested.SubscribeSafe(request => request.Cancel = document.HasChanges);
```

For keys in a window with controls, use [key bindings](key-bindings.md).

## Values from another thread

Controls may only change on the window's thread. `ui.Context.Sequencer` is that thread. Give it to `ObserveOn`, and values from a download or a timer arrive there:

```csharp
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Concurrency;

using var clock = new EverySignal(TimeSpan.FromSeconds(1), ThreadPoolSequencer.Instance)
    .ObserveOn(ui.Context.Sequencer)
    .SubscribeSafe(seconds => ui.Title = $"Open for {seconds} seconds");
```

`ObserveOn`, `Debounce` and the other operators that deal with time or threads all take a sequencer.

## Events of your own

Your classes can have streams like these. Declare one, and the build writes the rest. See [observables in any class](source-generator.md#observables-in-any-class).

## Controls in a window of your own

`UiWindow` gives its controls their input. If you put an `ElementHost` in an `IPlatformWindow` yourself, pass each stream to the method of the same name on `ElementInput`:

```csharp
using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

using var keyDown = window.KeyDown.SubscribeSafe(key => ElementInput.KeyDown(host, key));
using var keyUp = window.KeyUp.SubscribeSafe(key => ElementInput.KeyUp(host, key));
using var typed = window.TextInput.SubscribeSafe(character => ElementInput.TextInput(host, character));
using var pressed = window.PointerDown.SubscribeSafe(pointer => ElementInput.PointerDown(host, pointer));
using var moved = window.PointerMoved.SubscribeSafe(pointer => ElementInput.PointerMoved(host, pointer));
using var released = window.PointerUp.SubscribeSafe(pointer => ElementInput.PointerUp(host, pointer));
using var cancelled = window.PointerCancelled.SubscribeSafe(pointer => ElementInput.PointerCancelled(host, pointer));
using var left = window.PointerLeft.SubscribeSafe(_ => ElementInput.PointerLeft(host));
using var scrolled = window.Scrolled.SubscribeSafe(scroll => ElementInput.Scrolled(host, scroll));
```

Each method returns `true` when a control used the input.

## See also

- [App lifecycle](app-lifecycle.md)
- [Key bindings](key-bindings.md)
