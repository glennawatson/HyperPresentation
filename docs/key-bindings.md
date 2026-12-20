# Key bindings

A `KeyBindingRegistry` is one table that says which keys do which action. The controls' own commands (move, press, zoom, menus and so on) are in it from the start. Your app adds its own actions, ships a default file, and lets people change keys. One registry can serve every window, so a change reaches them all.

The registry is safe to use from any thread. Key presses read an immutable snapshot, so they never wait for a lock.

## 1. Define your actions

Give each action an id, a label people read, and a category. The category is the heading the editor files the action under. The keys after them are the defaults.

```csharp
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

var keys = new KeyBindingRegistry();

keys.Define(
[
    KeyAction.ForApp("file.save", "Save", "File", "Write the document to disk.", new KeyChord(Key.S, KeyModifiers.Control)),
    KeyAction.ForApp("file.open", "Open", "File", new KeyChord(Key.O, KeyModifiers.Control)),
    KeyAction.ForApp("view.fullscreen", "Full screen", "View", new KeyChord(Key.F11, KeyModifiers.None)),
]);
```

Run code when a person presses the keys of an action:

```csharp
using var invoked = keys.Invoked.SubscribeSafe(binding =>
{
    if (binding.Action.Id == "file.save")
    {
        Save();
    }
});
```

A `MenuItem` can name an action with `ActionId`. The item then shows the action's current keys, so a person who changes them sees the change in the menu, and any of the action's keys chooses the item.

## 2. Ship a default `.key.json`

The file is UTF-8 JSON. It has a `version` and a list of `bindings`. Each binding names an `action` and lists its `chords`. Fields the reader does not know are skipped, so a newer file still loads.

```json
{
  "version": 1,
  "bindings": [
    { "action": "file.save", "chords": ["Ctrl+S"] },
    { "action": "file.open", "chords": ["Ctrl+O", "Ctrl+Shift+O"] },
    { "action": "view.fullscreen", "chords": ["F11"] }
  ]
}
```

Load it once, before the window opens:

```csharp
await keys.LoadDefaultsFileAsync(defaultsPath, cancellationToken);
```

`LoadDefaults(ReadOnlySpan<byte>)` and `LoadDefaultsAsync(Stream, ...)` do the same from memory or a stream, for a file embedded in your assembly.

## 3. Load and save the person's changes

Only the actions a person changed are saved, so a new default in your next release still reaches everyone who did not touch that action.

```csharp
var problems = await keys.LoadOverridesFileAsync(userPath, cancellationToken);
```

Loading skips each bad entry and lists it in `problems` with its line and action, so one typo does not lose the rest. Show the list to the person or write it to your log.

Save after each change:

```csharp
using var saver = keys.Changed.SubscribeSafe(_ => saveNeeded = true);
// ...when saveNeeded is true, on your own schedule:
await keys.SaveOverridesFileAsync(userPath, cancellationToken);
```

`Changed` gives the bindings after every change. `ActionsChanged` speaks only when your app defines actions or loads a file, so a list of actions knows when to build its rows again. `Invoked` gives each action as its keys are pressed.

## 4. Give the registry to the window

```csharp
var options = new UiWindowOptions { KeyBindings = keys };
```

Pass the same registry in the options of every window. Without one, the window makes its own table with only the controls' usual keys.

## 5. Show the editor in a `.ui.json`

Expose the registry as a property on the view model, then bind the editor to it:

```json
{
  "class": "MyApp.SettingsView",
  "root": {
    "type": "Column",
    "children": [
      { "type": "Label", "text": "Keyboard shortcuts" },
      { "type": "KeyBindingEditor", "registry": { "bind": "KeyBindings" } }
    ]
  }
}
```

Everything in the editor is an ordinary control, so it follows the window's palette, high contrast themes and text size. Every part has a screen reader name, and the whole editor works from the keyboard.

- Actions sit under collapsible category headings.
- The search box finds an action by name. The second box finds it by the keys you press, for people who remember the keys but not the name.
- **Change** records the next keys. Escape cancels. Backspace removes the key.
- **Reset** returns one action to its default. **Reset all shortcuts** returns every action. **Undo last change** steps back one change.

### When two actions want the same keys

The editor never changes another action behind the person's back. It writes a message in words, such as:

> Ctrl + O is already used by Open. Use it for Save instead? Open will have no key for it.

Choosing **Use Ctrl + O for Save** fixes it in one step: Save gets the keys and Open is left with none. Choosing **Keep Open** (the button is named after the action that keeps its keys) leaves everything as it was. A host that builds its own editor does the same with `keys.Take(id, chord)`.

## The shared control commands

`ControlKeyActions.All` lists the 33 commands the controls use, grouped under `Moving`, `Choosing`, `Editing`, `Switching`, `Menus` and `Zoom`. Use those category names for your own actions when a host editor should list them beside the controls' commands.
