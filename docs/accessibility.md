# Screen readers and magnifiers

Every control publishes its name, role, state, value and actions. Screen readers reach that tree through AT-SPI on Linux, UI Automation on Windows and NSAccessibility on macOS.

## Screen magnifiers on Linux

KWin's zoom can follow two things: the text cursor and keyboard focus. They work differently on Wayland.

### The text cursor

The zoom follows the text cursor in text fields. The window tells KWin where the cursor is through the Wayland `zwp_text_input_v3` protocol, when a field takes focus and each time the cursor moves.

One gap remains on compositors that offer only version 1 of the protocol. KWin reads the first position before it has turned text input on, so its zoom starts following at the first cursor move. Version 2 does not have this gap.

A read-only field is followed only where the compositor offers version 2 of the protocol. Version 2 lets the window say where the cursor is without asking for the on-screen keyboard. In version 1, turning text input on asks for the keyboard, so read-only fields are left off there.

The protocol has no way to say that a field is read-only. An input method, such as one for Chinese or Japanese, can therefore still react to keys pressed in a read-only field. The field takes none of the text.

### Keyboard focus

The KWin zoom does not follow keyboard focus on controls such as buttons, check boxes and lists. This applies to every application on Wayland, and an application cannot change it.

KWin 6.8.4 turns its focus tracking off on Wayland because the accessibility library it uses can lock up the compositor. See `ZoomEffect::trackFocus` in [`src/plugins/zoom/zoom.cpp`](https://invent.kde.org/plasma/kwin/-/blob/v6.8.4/src/plugins/zoom/zoom.cpp). It can be forced on by setting `KWIN_WAYLAND_ZOOM_FORCE_LEGACY_FOCUS_TRACKING=1` in the environment KWin starts with. That is a KWin setting for the whole session, with the lock-up risk its authors describe, and we have not tested it.

The pointer is followed as usual, so a magnifier user can find the focused control by moving the pointer.
