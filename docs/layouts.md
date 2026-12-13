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
| `title` | no | `{ "bind": "Path" }` to text the window shows as its title, such as a view model's `WindowTitle`. |
| `interactions` | no | The view model's interactions the view answers, with a dialog, the file chooser, the clipboard or a static method. See [Interactions](#interactions). |
| `$schema` | no | Points editors at the schema. |

Add layouts to a project as `AdditionalFiles`; the `HyperPresentation.Controls` package does this for every `*.ui.json` under the project.

### Member order

The generator reads a layout once, from start to end, with `Utf8JsonReader`, and keeps no copy of the JSON. So a member comes before the members that need it:

- `class`, `viewModel` and `translate` come before `root`.
- `viewModel` comes before `title` and `interactions`, and `class` before both.
- An element's `type` is its first member.
- An element's `itemViews` comes before its signals, so a signal can hand on the item a child view shows.

A member out of order is reported as HUI028.

## Elements

Each element is an object whose first member is its `type`: a bare name from `HyperPresentation.Controls.Elements`, such as `Button`, or the full name of your own partial class marked `[GeneratedElement]` with a constructor without parameters. `name` makes the element a property of the generated class. `children` fills a panel; its order is the order on screen and for the keyboard. Every other member sets a property or wires a signal, written in camel case.

Every element takes `isEnabled`, `isVisible`, `width`, `height`, `grow` and `toolTip`. Panels also take `spacing` and `padding`, which default to the look's.

`contextMenu` lists the items of the menu a right click, the Menu key or Shift+F10 opens on the element. Its items are elements like a panel's children, usually `MenuItem` and `Separator`, and can be named and bound. An element with no menu of its own opens the nearest panel's above it, so one menu on a list or panel serves every child. The menu's `Opened` signal gives the element it opened on.

```json
{
  "type": "ListView",
  "itemList": { "bind": "Files", "text": "Name" },
  "contextMenu": [
    { "type": "MenuItem", "text": "Open", "clicked": { "command": "OpenFile" } },
    { "type": "Separator" },
    { "type": "MenuItem", "text": "Delete", "clicked": { "command": "DeleteFile" } }
  ]
}
```

`contextMenu` can instead be a `Menu` written whole, so its items can come from view models with `itemViews`, one item view per entry. A `MenuItem` with `isSeparator` set draws as a line, so one item layout can show both items and separators. A `SheetView` signals `contextRequested` with the sheet point the menu is for before the menu opens, so the view model can fill the entries for what is under the pointer.

```json
{
  "type": "SheetView",
  "contextRequested": { "command": "PreparePageMenu" },
  "contextMenu": { "type": "Menu", "itemViews": "PageMenu" }
}
```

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
| `bind` | A path through the view model, such as `Title` or `SelectedTab.Document.Title`. Each step is a property or field. The first step can also be a static property or field of the view model, such as a list of choices, which is read once. A step that is an `IObservable<T>` is followed. A step on an object that implements `INotifyPropertyChanged` is followed through its change reports, as a ReactiveUI `[Reactive]` property is. Any other step is read once when bound; a path of one such step warns (HUI015) unless the mode says so. |
| `mode` | `oneWay` (the default), `oneTime`, or `twoWay`. Two-way also writes the user's changes back, to a member that is both `IObservable<T>` and `IObserver<T>`, such as a `Signal<T>`, or to a settable property. On a longer path, changes go to the last step of the latest owner. |
| `invert` | Turns a `bool` over on the way, both ways. |
| `convert` | The full name of a static method, such as `MyApp.Views.Pictures.ToImage`, that takes each value the path gives and returns the value the element takes. The generated code calls it directly. A converted binding goes one way; `invert` applies after it. |

Numbers of different types bind both ways. A number box or slider takes a `double`, and can be bound to an `int`, `decimal` or any other number. A value C# converts without loss passes as it is. Any other goes through `System.Convert`, which rounds to the nearest whole number, with halves going to the even one. A value the target cannot hold is reported to the binding's error handler. An enum counts as its underlying number, so `"selectedIndex": { "bind": "Paper", "mode": "twoWay" }` keeps a combo box on an enum property whose members are numbered in the order of the list.

When a step of a path gives `null`, the element gets the property type's default until the step gives an object again. When an earlier step changes, the binding stops following the old owner and follows the new one.

A property can be bound two-way when its element marks it `[UserChanges(nameof(Signal))]`: the element reports only the user's changes on that signal, never changes made from code, so a binding never echoes back to the view model. Every built-in input marks its value: `isChecked`, `isOn`, `text`, `value`, `selectedIndex`, `selectedNode`, `selectedDate`, `date`, `selectedColor`, `isExpanded` and `position`.

## Views of view models

A panel can show views of view models, picked from the project's other layouts by the type each layout's `viewModel` names.

```json
{ "type": "TabView", "itemViews": { "bind": "Tabs", "selected": "SelectedTab" }, "closeRequested": { "command": "CloseTab" } },
{ "type": "Column", "contentView": "SelectedTab.Sidebar" }
```

| Member | Meaning |
| --- | --- |
| `itemViews` | A path to an `IEnumerable<T>`. The panel gets one view per item, in order. An `INotifyCollectionChanged` collection, such as an `ObservableCollection<T>`, is followed: adds, removes, moves and replaces change only the views they touch. An item with no view gets a hidden placeholder so places still match. |
| `contentView` | A path to one view model. The panel shows its view, and swaps it when the path gives another object. |
| `view` | Optional. The class of the one layout to use. Without it, every layout whose view model fits is a candidate, and the most derived view model is tried first, so a `PdfTabViewModel` gets its own view and other tabs get the base view. |
| `selected` | `itemViews` only, on an element with `SelectedIndex` and `SelectionChanged` such as a `TabView`. Keeps the selection on the item the path gives, and writes the user's choice back when the path's last step can be written. |

A signal on an element with `itemViews` that reports an element, such as a `TabView`'s `closeRequested`, hands on the item that element shows instead. Each view's bindings end when its item leaves, and all of them end with `Bind`'s result.

A `TreeView` shows a tree of view model items with `itemTree`:

```json
{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Children", "selected": "SelectedNode" } }
```

`bind` is a path to the items at the top, an `IEnumerable<T>`. `text` names the member of an item that gives its row's text, or a static method that takes the item such as `MyApp.ViewModels.Pages.Describe`, or without it the item's own `ToString()`, and `children` the member that gives the items under it, also an `IEnumerable<T>`; without `children` every item is a leaf. Null items are left out, and an item that holds itself is shown once more without its children again. A new set of items from the path rebuilds the rows. `selected` keeps the tree's current row on the item the path gives, and writes the user's choice back when the path's last step can be written.

A `ListView` shows a collection of view model items with `itemList`:

```json
{ "type": "ListView", "itemList": { "bind": "Results", "text": "Location", "selected": "SelectedResult", "activated": "OpenCommand" } }
```

`bind` is a path to an `IEnumerable<T>`, and `text` names the member of an item that gives its row's text, or a static method that takes the item, or without it the item's own `ToString()`. An `INotifyCollectionChanged` collection is followed through its changes. `selected` works as it does for a tree, and `activated` is a path to an `ICommand` run with the item of each row the user opens, when it can run with it. `activated` can instead name a public method of the view model that takes the item, such as `"activated": "GoTo"` for `GoTo(Page page)`, which is called with the item of each row opened, as a WinForms ItemActivate handler is.

A `ComboBox` takes `itemList` too, as a WinForms combo box takes a data source, a display member and a selected item: `{ "type": "ComboBox", "itemList": { "bind": "Printers", "text": "Name", "selected": "SelectedPrinter" } }`. Its rows are chosen but never opened, so it takes no `activated`.

## Translation

A layout's text can go through the app's translation, so the view shows it in the reader's language and follows a change of language while it is open. Name a public static method that takes the text as the layout writes it and gives it in the current language, again each time the language changes:

```csharp
public static class LayoutText
{
    public static IObservable<string> Watch(string text) => Strings.Changes.Select(_ => Strings.Get(text));
}
```

Name it for every layout in the project with an MSBuild property, or for one layout with `translate`:

```xml
<PropertyGroup>
  <HyperPresentationTranslate>MyApp.Views.LayoutText.Watch</HyperPresentationTranslate>
</PropertyGroup>
```

```json
{ "class": "MyApp.Views.SettingsView", "viewModel": "MyApp.SettingsViewModel", "translate": "MyApp.Views.LayoutText.Watch", "root": { } }
```

While the view is bound, each text the layout writes for a property that holds text people read follows the translation: labels, button and menu text, titles, headers, place holders, tool tips, messages, accessible names and the choices of a list. A field's own text, names, addresses and patterns are left as written, and so is text bound to the view model, which the view model translates itself. `"translate": ""` turns the project's translation off for one layout. A layout without a view model is never bound, so it keeps its text as written. Element properties that hold text people read are marked with `DisplayText`.

## Commands

`{ "command": "Path" }` wires a signal to a view model `ICommand`, such as a ReactiveUI `[ReactiveCommand]`:

```json
{ "type": "Button", "text": "Save", "clicked": { "command": "Save" } },
{ "type": "Button", "text": "Close", "clicked": { "command": "Close", "parameter": { "bind": "SelectedTab" } } },
{ "type": "MenuItem", "text": "Zoom in", "activated": { "command": "Zoom", "parameter": 1.25 } }
```

The element is enabled only while `CanExecute` says the command can run, and follows `CanExecuteChanged`. Each signal runs the command when it can. `parameter` is a string, number or bool, or `{ "bind": "Path" }` for the path's latest value. A command with a typed `Execute`, as a ReactiveUI command has, gets a written value as the type it takes: `"hand"` names the `Hand` value of an enum, and `2` is a `double` for a command of `double`. A value that does not fit is reported. Without one, the command takes the signal's value when it has a typed `Execute` that takes it, as a ReactiveUI command does, and `null` otherwise.

## Interactions

`interactions` answers a view model's ReactiveUI `Interaction<TInput, TOutput>`, or any member with a `RegisterHandler` of the same shape, while the view is bound:

```json
"interactions": [
  { "bind": "ConfirmClose", "view": "MyApp.Views.ConfirmView" },
  { "bind": "AskName", "viewModel": "MyApp.NamePromptViewModel" },
  { "bind": "PickFiles", "files": { "title": "Open", "multiple": true, "filters": [ { "name": "PDF", "patterns": [ "*.pdf" ] } ] } },
  { "bind": "PickSavePath", "files": { "title": "Save as", "save": true } },
  { "bind": "CopyText", "clipboard": "copy" },
  { "bind": "PasteText", "clipboard": "paste" },
  { "bind": "OpenLink", "method": "MyApp.Shell.OpenLink" },
  { "bind": "SelectedTab.ConfirmDelete", "view": "MyApp.Views.ConfirmView" }
]
```

`bind` names a member of the view model, or a dotted path such as `SelectedTab.ConfirmDelete`. Through a path, the handler moves to the interaction each new owner gives, so a window can answer the interactions of whichever tab is selected.

With `view`, or with a layout whose view model fits the input, the input is shown in that view as a dialog over the window. A layout whose root is a `Dialog` is shown as it is; any other root is put in a new dialog. A `Button` with `"dialogAction": "accept"` or `"cancel"` closes it. So does the `Dialog`'s `dialogResult`, which a view model can drive when it decides itself, for example after checking a password: `"dialogResult": { "bind": "Answered" }` follows an `IObservable<bool>`, where `true` accepts and `false` cancels. The output is whether it was accepted for a `bool`, the input when it fits, the input's `Result` when it has one that fits, and the output type's default otherwise.

With `"window": true` as well, the view opens in a window of its own beside the window that asks, rather than as a dialog over it: `{ "bind": "NewWindow", "window": true }` shows a second `MainViewModel` in a second main window. The window that asks must run in a `UiWindowGroup`, which opens the new window. The output is `true` for a `bool` once the user closes the window, and the input or its `Result` as for a dialog.

With `viewModel`, a new instance of that class is built from the input through its public constructor that takes the input, and its view is shown in the same way. This suits an input that is a plain request record and a view model that holds what the user types. Once accepted, the output is the built view model when it fits, or its `Result`; a cancelled dialog answers with the output type's default, and a `bool` output is whether it was accepted.

With `files`, the window's system file chooser is shown, or a drawn one where the system has none. `title`, `multiple`, `folders`, `save` and `filters` set the request; an input that is a `FilePickerRequest` is used as it is, and a `string` input is the name a save suggests. The output is the chosen paths as a `string[]`, or the first as a `string`.

With `clipboard`, the window's clipboard answers. `"copy"` puts a `string` input on it, and answers with whether it got there for a `bool` output. `"paste"` answers with the text on it, or `null` when there is none.

With `method`, a public static method, written as `Namespace.Type.Method`, is called with the input. It suits work the app does itself, such as opening a link with the system. The output is what the method returns when that fits, `true` for a `bool` output when it does not, and the output type's default otherwise.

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

A class with a `viewModel` also implements `IView<TViewModel>`, which is how views of view models are built and bound. `UiWindow.Show(window, view, viewModel, options, owned)` runs a view in a platform window: it attaches the tree, then binds it, so the `title` reaches the window, and ends the bindings when the window is disposed. Run a window with `UiWindow.Run`: it makes the window's `WindowSynchronizationContext` the thread's context, so work a view model posts, such as a ReactiveUI scheduler built on `SynchronizationContext.Current`, runs on the window's thread between frames.

An app with more than one window runs them on one thread in a `UiWindowGroup`. Give it a function that opens a platform window, such as `() => LinuxPlatform.Open(appId, preference)`, and attach the first window with `group.Attach(window, view.Content, options, owned)` in place of `UiWindow.Attach`. Views the layouts open with `"window": true` then open alongside it. Every window shares one `WindowSynchronizationContext`, and a post wakes each of them. `group.Run()` reads every window's events until the windows the app attached close, then closes the ones the group opened. `group.Restyle(options)` restyles every window and keeps each window's own title. A title a layout gives before its tree is in a window waits for the window, so a view bound before it is opened still shows its title.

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
| HUI005 | error | The value does not fit the property's type: a date that is not a real ISO date, a colour that is not a hex code, a tree item without text, or a `method` or `translate` that names no method of the right shape. |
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
| HUI022 | error | No layout in the project shows the view model type a view binding or interaction needs. |
| HUI023 | error | A `command` path does not give an `ICommand`. |
| HUI024 | error | An `itemViews`, `itemTree` or `itemList` path, or an `itemTree` item's `children`, does not give an `IEnumerable<T>` of the items. |
| HUI025 | error | An interaction member has no `RegisterHandler` of the right shape, or its output does not fit a file chooser. |
| HUI026 | error | `itemViews` or `contentView` on an element that is not a panel, or on a panel that also has `children` or another view binding. |
| HUI027 | error | Two layouts bind the same view model, so a view binding must name one with `view`. |
| HUI028 | error | A member comes after one that needs it: see [Member order](#member-order). |
| HUI100 | warning | The result of `Bind` is dropped, so the bindings are never disposed. |
