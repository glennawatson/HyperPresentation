# Layouts

A layout is a `*.ui.json` file that the HyperPresentation source generator turns into a partial C# class at build time. Nothing is parsed or reflected over when the app runs, so views are trim and Native AOT safe. This page is the full format; [layout elements](layout-elements.md) lists every element and member, and [`hyperpresentation-layout.schema.json`](../src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json) gives editors the same list for completion and checking. A test writes both from the element types, so neither falls behind them.

## The file

```json
{
  "$schema": "https://github.com/glennawatson/HyperPresentation/blob/main/src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json",
  // Comments are allowed, as in C#.
  "class": "MyApp.Views.SettingsView",
  "viewModel": "MyApp.ViewModels.SettingsViewModel",
  "root": { "type": "Column", "children": [ { "type": "Label", "text": "Reading" } ] }
}
```

| Member | Required | Meaning |
| --- | --- | --- |
| `class` | yes | The namespace-qualified partial class the generator writes. Write the other half yourself to add code. |
| `viewModel` | when anything binds | The full metadata name of the view model `Bind` takes. |
| `root` | yes | The root element. |
| `$schema` | no | Points editors at the schema. |

Add layouts to a project as `AdditionalFiles`; the `HyperPresentation.Controls` package does this for every `*.ui.json` under the project.

## Elements

Each element is an object with a `type`: a bare name from `HyperPresentation.Controls.Elements`, such as `Button`, or the full name of your own class that derives from `Element` and has a constructor without parameters. `name` makes the element a property of the generated class. `children` fills a panel; its order is the order on screen and for the keyboard. Every other member sets a property or wires a signal, written in camel case.

Every element takes `isEnabled`, `isVisible`, `width`, `height`, `grow` and `toolTip`. Panels also take `spacing` and `padding`, which default to the look's.

## Values

A member set to a literal takes the value as the property's type needs it:

| Property type | Written as | Example |
| --- | --- | --- |
| `string` | a string | `"text": "Save"` |
| `bool` | `true` or `false` | `"isDefault": true` |
| `double` | a number | `"value": 12.5` |
| `int` | a whole number | `"rows": 4` |
| an enum | the member's name, in any casing | `"kind": "multiLine"` |
| `uint` colour | `#RRGGBB`, `#AARRGGBB` or a whole ARGB number | `"selectedColor": "#3D6FB6"` |
| `DateOnly` | an ISO date | `"date": "2026-03-15"` |
| a list | an array of any of these | `"items": [ "Day", "Week" ]` |
| a list of lists | nested arrays, as a table's rows are | `"rows": [ [ "Guide", "12" ], [ "Notes", "3" ] ]` |
| `TreeNode` | its text for a leaf, or `{ "text", "children" }` | `"roots": [ "Leaf", { "text": "Folder", "children": [ "Inner" ] } ]` |

A nullable property takes the same values as its underlying type. A value of any other type, such as an `ImagePixels`, can only be bound.

## Bindings

`{ "bind": "Member" }` binds a property to a view model member instead of a literal.

| Key | Meaning |
| --- | --- |
| `bind` | The view model's property, field or method result. An `IObservable<T>` is followed, so every value reaches the element on the UI thread's next frame. A plain member is read once when bound; the generator warns (HUI015) unless the mode says so. |
| `mode` | `oneWay` (the default), `oneTime`, or `twoWay`. Two-way also writes the user's changes back, to a member that is both `IObservable<T>` and `IObserver<T>`, such as a `Signal<T>`, or to a settable property. |
| `invert` | Turns a `bool` over on the way, both ways. |

A property can be bound two-way when its element marks it `[UserChanges(nameof(Signal))]`: the element reports only the user's changes on that signal, never changes made from code, so a binding never echoes back to the view model. Every built-in input marks its value: `isChecked`, `isOn`, `text`, `value`, `selectedIndex`, `selectedNode`, `selectedDate`, `date`, `selectedColor`, `isExpanded` and `position`.

## Signals

A member named after one of an element's `IObservable<T>` properties wires that signal:

```json
{ "type": "Button", "text": "Save", "clicked": "Save" },
{ "type": "TreeView", "roots": { "bind": "Chapters" }, "activated": "Open" },
{ "type": "Table", "rows": { "bind": "Documents" }, "sorted": { "bind": "SortRequests" } }
```

A string names a view model method that takes nothing or the signal's value, such as `void Open(TreeNode chapter)` or `void Order(TableSort sort)`. `{ "bind": "Member" }` names an `IObserver<T>` member the values go to. The subscriptions belong to what `Bind` returns.

## The generated class

The generator writes, in the class the layout names:

- `Content`, the root element, built on first use;
- a property for each named element;
- `Bind(viewModel)`, which subscribes every binding and signal and returns one `IDisposable` that ends them all. Keep it and dispose it with the view; the HUI100 analyzer warns when a call's result is dropped.

Two hooks let the hand-written half finish the job. The generator declares each only when you write it, with your access modifier:

```csharp
public sealed partial class SettingsView
{
    // Runs once, after the tree is built and before anything binds.
    private partial void OnBuilt(Column content) => Name.ToolTip = "Shown in the title bar";

    // Runs after the layout's own bindings, to add more in code.
    private partial void OnBound(SettingsViewModel model, MultipleDisposable bindings) =>
        bindings.Add(model.Saved.SubscribeSafe(static _ => { }));
}
```

## Platform conventions

Layouts do not say which platform they are for. The controls follow the one they run on, read once from the operating system and, on Linux, `XDG_CURRENT_DESKTOP`, and kept in `ElementHost.Conventions`:

| Habit | macOS | Windows | KDE | GNOME and others |
| --- | --- | --- | --- | --- |
| Shortcut key | Command | Control | Control | Control |
| Move by word | Option | Control | Control | Control |
| Command with the arrows | line and text ends | | | |
| Shortcut labels | `⇧⌘S` | `Ctrl+Shift+S` | `Ctrl+Shift+S` | `Ctrl+Shift+S` |
| Default dialog button | last | first | first | last |

The platform layers report Command as `KeyModifiers.Control` on macOS, so a menu item's `shortcutModifiers` of `control` means the shortcut key everywhere. A menu item with a `shortcutKey` and no `shortcut` text writes its label the platform's way. List a dialog's buttons once in a `DialogButtons` row and each platform orders them as its own.

## Diagnostics

Mistakes are reported at their line and column in the layout:

| Rule | Severity | Problem |
| --- | --- | --- |
| HUI001 | error | The layout is not JSON. |
| HUI002 | error | `class` is missing or not a class name. |
| HUI003 | error | The element type is unknown. |
| HUI004 | error | The property is unknown, read-only, or not a signal. |
| HUI005 | error | The value does not fit the property's type: a date that is not a real ISO date, a colour that is not a hex code, a tree item without text. |
| HUI006 | error | An element name is used twice. |
| HUI007 | error | An element name cannot be a property of the class. |
| HUI008 | error | The view model type is not found. |
| HUI009 | error | The view model has no such member. |
| HUI010 | error | A binding's type does not fit the property. |
| HUI011 | error | A binding cannot be two-way: the member cannot be written, or the property reports no user changes. |
| HUI012 | error | A signal cannot reach its method or observer. |
| HUI013 | error | `children` on an element that is not a panel. |
| HUI014 | error | A binding in a layout with no `viewModel`. |
| HUI015 | warning | A bound member is not observable, so it is read once. |
| HUI016 | error | An enum has no member of that name. |
| HUI017 | error | The element type is abstract or has no constructor without parameters. |
| HUI018 | error | The layout has no `root`. |
| HUI019 | error | Two layouts build the same class. |
| HUI020 | error | The project does not reference HyperPresentation.Controls. |
| HUI021 | warning | The layout has a member the format does not know. |
| HUI100 | warning | The result of `Bind` is dropped, so the bindings are never disposed. |
