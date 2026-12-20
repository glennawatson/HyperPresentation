# App lifecycle

## Files, links and a second launch

`Activation.Parse(args, App.LinkSchemes, Environment.CurrentDirectory, false)` tells a launch's files from its links: an argument starting with one of the app's schemes is a link, and a `file:` URI or any other argument not starting with `-` is a file.

`SingleInstance` keeps one running copy for each person, the same way on Linux, Windows and macOS:

```csharp
var instance = await SingleInstance.StartAsync(App.Id, args, App.Folders.State, cancellationToken);
if (instance is null)
{
    return; // The running app was told.
}

await using (instance)
{
    using var launches = instance.Launches
        .ObserveOn(window.Context.Sequencer)
        .SubscribeSafe(arguments => Open(Activation.Parse(arguments, App.LinkSchemes, Environment.CurrentDirectory, true)));
    window.Run();
}
```

The first launch holds a lock file in the app's state folder and listens on a named pipe that only the same person can open. `Launches` signals on a pool thread, so `ObserveOn` brings each launch to the window's thread. The paths of a second launch are read against the running app's working directory, so pass full paths where that matters.

Bring the window forward with `window.Platform.Raise(token)`. On Wayland only a launcher's token can do that, so let the second launch hand over its `XDG_ACTIVATION_TOKEN` with its arguments. Elsewhere the token is not needed and may be empty.

On macOS, Finder hands files and links to a running app in another way. `MacOSPlatform.OpenedItems()` gives each batch, on the main thread, in the form `Activation.Parse` reads.

## Closing, focus and scale

| Signal | What it tells |
| --- | --- |
| `UiWindow.CloseRequested` | A person asked to close the window. Set `Cancel` to keep it open. `Close()` and disposing do not ask. |
| `UiWindow.ActiveChanged` | The window gained or lost the keyboard. |
| `UiWindow.ScaleChanged` | The window's scale changed, as when it moved to a display of another scale. |
| `Termination.Requested` | The system sent a termination, interrupt or hang up signal. Set `Cancel` to stay running. |

`Termination` does not hear a Windows log out or a macOS quit event. `SessionEnding`, below, does.

## The window and the system

The generated app class has these signals. Subscribe before or after the window opens. They arrive on the window thread. Without a generated class, a `UiWindow` has `HiddenChanged`, `DisplaysChanged`, `PreferencesChanged`, `Suspending`, `Resumed`, `SessionEnding` and `Preferences`.

| Member | What it tells |
| --- | --- |
| `HiddenChanged` | The window became hidden, such as minimized, or is seen again. |
| `DisplaysChanged` | A display was added, removed or rearranged. |
| `Preferences`, `PreferencesChanged` | Theme, high contrast, reduced motion, text scale, language and power saving. |
| `Suspending`, `Resumed` | The computer is about to sleep, or woke. |
| `SessionEnding` | Log out, shut down or a quit event. Set `Cancel` while handling it to ask the session not to end. |

| Signal | Linux | Windows | macOS |
| --- | --- | --- | --- |
| Hidden | X11 `_NET_WM_STATE_HIDDEN`; Wayland `suspended` state (`xdg_wm_base` 6) | `IsIconic` after `WM_SIZE` | miniaturized or `occlusionState` |
| Displays | the root window's `ConfigureNotify` on X11; `wl_output` globals on Wayland | `WM_DISPLAYCHANGE` | `NSApplicationDidChangeScreenParametersNotification` |
| Theme, contrast, motion | settings portal | registry and `SystemParametersInfo` | `effectiveAppearance` and `NSWorkspace` |
| Text scale | GNOME's `text-scaling-factor` | accessibility text size | always 1: macOS has no system setting |
| Language | read once at start | `GetUserDefaultLocaleName` | `NSLocale.preferredLanguages` |
| Power saving | power profile monitor portal | battery saver | low power mode |
| Sleep and waking | logind `PrepareForSleep` | `WM_POWERBROADCAST` | `NSWorkspace` notifications |
| End of session | inhibit portal | `WM_QUERYENDSESSION` | `applicationShouldTerminate:` and will power off |

On Linux a desktop without a portal leaves that preference unknown. Windows may end the session anyway after a few seconds. On macOS the power off notification cannot be refused, and the app becomes the application's delegate only when it has none.
