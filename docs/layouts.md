# Layouts

A layout is a `*.ui.json` file that the HyperPresentation source generator turns into a partial C# class at build time. Nothing is parsed or reflected over when the app runs, so views are trim and Native AOT safe. This page is the full format; [layout elements](layout-elements.md) lists every element and member, and [`hyperpresentation-layout.schema.json`](../src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json) gives editors the same list for completion and checking. A test in `HyperPresentation.Controls.Generator.Tests` builds both from the element types and fails when a checked-in file differs; run it with `HYPERPRESENTATION_WRITE_SCHEMA=1` to write them again.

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
| `control` | no | Makes the layout a [reusable control](custom-controls.md#write-a-control-in-a-layout) rather than a view. |
| `root` | yes | The root element. |
| `title` | no | `{ "bind": "Path" }` to text the window shows as its title, such as a view model's `WindowTitle`. |
| `fullScreen` | no | `{ "bind": "Path" }` to a `bool`: the window covers its screen while it is `true`, as a presentation does. |
| `theme` | no | The built-in theme the window is drawn in: `light`, `dark`, `highContrast`, `highContrastDark` or `system` (the desktop's own scheme, where it can be read), or `{ "bind": "Path" }` to a `ThemeKind` on the view model. See [Themes](#themes). |
| `icons` | no | Named icons the controls of the layout show by their `iconName`, each from a file that the build bakes and embeds. See [Icons](#icons). |
| `interactions` | no | The view model's interactions the view answers, with a dialog, the file chooser, the clipboard or a static method. See [Interactions](#interactions). |
| `storyboards` | no | Named storyboards that move elements of the root. See [animation](animation.md). |
| `$schema` | no | Points editors at the schema. |

Add layouts to a project as `AdditionalFiles`; the `HyperPresentation.Controls` package does this for every `*.ui.json` under the project.

### Member order

The generator reads a layout once, from start to end, with `Utf8JsonReader`, and keeps no copy of the JSON. So a member comes before the members that need it:

- `class`, `viewModel`, `control` and `translate` come before `root`.
- `storyboards` comes after `root`, whose elements it names.
- `viewModel` comes before a bound `title`, `fullScreen`, `theme` and `interactions`, and `class` before all of them. `class` comes before `icons`, and `viewModel` before any icon that binds.
- An element's `type` is its first member.
- An element's `itemViews` comes before its signals, so a signal can hand on the item a child view shows.

A member out of order is reported as HUI028.

## Elements

Each element is an object whose first member is its `type`: a bare name from `HyperPresentation.Controls.Elements`, such as `Button`, or the full name of your own partial class that lists `IGenerated` and, for a panel, `IPanel` (down) or `IHorizontal` (across), or `IRowView` for a view of rows, with a constructor without parameters; see [your own controls](custom-controls.md). `name` makes the element a property of the generated class. `children` fills a panel; its order is the order on screen and for the keyboard. Every other member sets a property or wires a signal, written in camel case.

### Where the members come from

The generator reads each element's members from its C# type, so a layout can set every public property that has a setter, and every observable the element exposes as a signal. Nothing is listed by hand: add a public property to a control, or add a new control, and a layout can use it with no change to the generator. A property marked `[Browsable(false)]`, such as the tab under the pointer, is for code and is not offered. The generator also reads the element's other abilities from the interfaces its type implements:

- An element that implements `IElement` and is a panel (it has `Children`) takes `children`.
- An element that implements `ITextRows` takes `itemList`; one that also implements `IActivatableRows` can have its rows opened, by an `activated` command or method.
- An element that implements `ICellRows` takes `itemList` with `cells`, and one that implements `ITileRows` takes it with an `image`.
- An element that implements `ITreeRows` takes `itemTree`.
- An element with an `IconName` property takes `iconSource`.
- An element with a property that holds other elements takes them under that property's name: see [named places](custom-controls.md#named-places-for-other-controls).

Naming a member the element does not have is an error (HUI004) whose message lists the members it does have, so a misspelling shows the right names at once.

Every element takes `isEnabled`, `isVisible`, `width`, `height`, `grow`, `opacity`, `offsetX`, `offsetY` and `toolTip`, and the [hints for screen readers](accessibility.md#tell-readers-more-than-the-screen-shows). Panels also take `spacing` and `padding`, which default to the look's.

`contextMenu` lists the items of the menu a right click, the Menu key or Shift+F10 opens on the element. Its items are elements like a panel's children, usually `MenuItem` and `Separator`, and can be named and bound. An element with no menu of its own opens the nearest panel's above it, so one menu on a list or panel serves every child. The menu's `Opened` signal gives the element it opened on.

On a list, tree, table or tile view, a right click makes the row under it current before the menu opens, so the menu's commands can act on the current row. The Menu key opens the menu under the current row. A `TabView`'s menu opens on its tabs alone, after `contextRequested` says which tab, and not inside a page. A menu with no shown item does not open.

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

`contextMenu` can be bound to a view model member that gives a `Menu`, as `{ "bind": "Menu" }`. It can instead be a `Menu` written whole, so its items can come from view models with `itemViews`, one item view per entry. A `MenuItem` with `isSeparator` set draws as a line, so one item layout can show both items and separators. A `SheetView` signals `contextRequested` with the sheet point the menu is for before the menu opens, so the view model can fill the entries for what is under the pointer.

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
| `uint` colour | `#RRGGBB`, `#AARRGGBB` or a whole ARGB number; every `uint` holds a colour, so use an `int` or a `long` for a plain number | `"selectedColor": "#3D6FB6"` |
| `DateOnly`, `TimeOnly` | an ISO date or time | `"date": "2026-03-15"` |
| `KeyChord` | modifiers and a key joined by `+`; `Ctrl`, `Cmd` and `Win` are accepted | `"shortcut": "Ctrl+Shift+S"` |
| a type with a public constructor, such as a record | an object whose members are the constructor's parameters, in camel case; a parameter left out takes its default | `"origin": { "x": 4, "y": 8 }` |
| a class or struct with a constructor without parameters and public settable properties | an object whose members are those properties, in camel case; a property left out keeps the value the type gives it. A property with no setter, a private or `static` one and an indexer are not members | `"margin": { "left": 4, "top": 8 }` |
| a type with a public static `Parse(string)` or a constructor of one string | a string | `"version": "1.2"` |
| a list | an array of any of these | `"items": [ "Day", "Week" ]` |
| a list of numbers | an array of numbers, to a property that holds `double`, `int` or any other number, such as a chart's `values` | `"values": [ 3, 9, 6.5 ]` |
| a list of lists | nested arrays, as a table's rows are | `"rows": [ [ "Guide", "12" ], [ "Notes", "3" ] ]` |
| a list of objects | an array of objects, as a chart's series are | `"series": [ { "name": "North", "values": [ 3, 9 ] } ]` |
| `TreeNode` | a record, so an object of its constructor's parameters | `"roots": [ { "text": "Folder", "children": [ { "text": "Inner" } ] } ]` |

A nullable property takes the same values as its underlying type, or `null`. A `double` or `float` also takes `"NaN"`, `"Infinity"` and `"-Infinity"`, and the bytes of a picture are written as an array of numbers from 0 to 255. An object written for a property is its value unless its first member is a binding's `bind`, `mode`, `invert`, `convert` or `equals`. Which types a layout can write is read from the types themselves, so a new property of any of these types, or a new class of settable properties, can be written inline with no change to the generator. A value of any other type, such as an `IBlockSource` or a delegate, can only be bound. A name that the type does not have is reported with the names it does have: HUI004 for an element's own members, and HUI005 for the members of an object or record written as a value.

### Scroll bars

`ScrollView`, `ListView` and the row views (`Table`, `TreeView`, `TileView`) take three scroll bar members: `barVisibility` (`auto` shows the bar when the content overflows, `always` shows it and `hidden` never does), `thumbSize` (the shortest the thumb gets, in device pixels; 0 uses the theme's) and `scrollStep` (how far one wheel notch scrolls, in device pixels; 0 scrolls three rows). The thumb drags, a press on the track scrolls a page towards it, and the bar lights up under the pointer. A press on a bar never chooses the row beneath it.

### Following the selection

`ListView`, `Table`, `TreeView` and `TileView` scroll just far enough to show a selection your app sets, through a binding or from code. So a list of pages bound to the page being read keeps that page in view. A list the user scrolls stays where they left it until the selection moves again. Set `followsSelection` to `false` to leave the scrolling to the user, or bind it to a setting:

```json
{ "type": "TileView", "tiles": { "bind": "Pages" }, "selectedIndex": { "bind": "CurrentPage", "mode": "twoWay" }, "followsSelection": { "bind": "ListFollowsPage" } }
```

### Themes

Every control draws from the window's palette, so a theme is only a palette. `theme` in a layout, or `UiWindowOptions.Palette` in code, picks one. The built-in themes are `light` and `dark` (the calm schemes), `highContrast` (black on white) and `highContrastDark` (white on black with a yellow accent), whose text all reads at 7:1 or better, and `system`, which uses the KDE colour scheme the user chose, else a dark scheme when `GTK_THEME` names a dark variant, else `light`. `Themes.For(kind)` gives the palette of a theme in code. The `system` theme reads settings files and the environment only; it does not call the platform.

## Bindings

`{ "bind": "Member" }` binds a property to a view model member instead of a literal.

| Key | Meaning |
| --- | --- |
| `bind` | A path through the view model, such as `Title` or `SelectedTab.Document.Title`. Each step is a property or field. The first step can also be a static property or field of the view model, such as a list of choices, which is read once. A step that is an `IObservable<T>` is followed, except a last step that already is what the property takes: a ReactiveUI command bound to a command property is given as the command. A step on an object that implements `INotifyPropertyChanged` is followed through its change reports, as a ReactiveUI `[Reactive]` property is. Any other step is read once when bound; a path of one such step warns (HUI015) unless the mode says so. |
| `mode` | `oneWay` (the default), `oneTime`, or `twoWay`. Two-way also writes the user's changes back, to a member that is both `IObservable<T>` and `IObserver<T>`, such as a `Signal<T>`, or to a settable property. On a longer path, changes go to the last step of the latest owner. |
| `invert` | Turns a `bool` over on the way, both ways. |
| `convert` | The full name of a static method, such as `MyApp.Views.Pictures.ToImage`, that takes each value the path gives and returns the value the element takes. The generated code calls it directly. A converted binding goes one way; `invert` applies after it. |
| `equals` | A value to compare with, written as the path's type takes it, such as an enum member's name. The binding is a `bool` that is `true` while the path gives that value, so a button or a menu item can show which choice is in force: `"isChecked": { "bind": "Tool", "equals": "pen" }`. It goes one way, and `invert` applies after it. |

Numbers of different types bind both ways. A number box or slider takes a `double`, and can be bound to an `int`, `decimal` or any other number. A value C# converts without loss passes as it is. Any other goes through `System.Convert`, which rounds to the nearest whole number, with halves going to the even one. A value the target cannot hold is reported to the binding's error handler. An enum counts as its underlying number, so `"selectedIndex": { "bind": "Paper", "mode": "twoWay" }` keeps a combo box on an enum property whose members are numbered in the order of the list.

When a step of a path gives `null`, the element gets the property type's default until the step gives an object again. When an earlier step changes, the binding stops following the old owner and follows the new one.

A property can be bound two-way when its element has a signal of the user's changes named after it: a public `IObservable<T>` called `<Property>Changed`, the usual ComponentModel name: `PositionChanged` for `Position`, `IsCheckedChanged` for `IsChecked`, `SelectedIndexChanged` for `SelectedIndex`. The element reports only the user's changes on that signal, never changes made from code, so a binding never echoes back to the view model. Every built-in input has one for its value: `isChecked`, `isOn`, `text`, `value`, `selectedIndex`, `selectedNode`, `selectedDate`, `date`, `selectedColor`, `isExpanded` and `position`.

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

A signal on an element with `itemViews` that reports an element, such as a `TabView`'s `closeRequested`, hands on the item that element shows instead. So does one whose value names an element, such as `contextRequested`, when the view model's method or command takes the item. Each view's bindings end when its item leaves, and all of them end with `Bind`'s result.

A `TreeView` shows a tree of view model items with `itemTree`:

```json
{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Children", "selected": "SelectedNode" } }
```

`bind` is a path to the items at the top, an `IEnumerable<T>`. `text` names the member of an item that gives its row's text, or a static method that takes the item such as `MyApp.ViewModels.Pages.Describe`, or without it the item's own `ToString()`, and `children` the member that gives the items under it, also an `IEnumerable<T>`; without `children` every item is a leaf. An item opens and closes with its own `IsExpanded` when it has one, or with the `bool` member `expanded` names: rows open as the items say, follow an item that reports the change through `INotifyPropertyChanged`, and write back what the user opens and closes when the member can be written. Null items are left out, and an item that holds itself is shown once more without its children again. A new set of items from the path rebuilds the rows. `selected` keeps the tree's current row on the item the path gives, and writes the user's choice back when the path's last step can be written.

A `ListView` shows a collection of view model items with `itemList`:

```json
{ "type": "ListView", "itemList": { "bind": "Results", "text": "Location", "selected": "SelectedResult", "activated": "OpenCommand" } }
```

`bind` is a path to an `IEnumerable<T>`, and `text` names the member of an item that gives its row's text, or a static method that takes the item, or without it the item's own `ToString()`. An `INotifyCollectionChanged` collection is followed through its changes. `selected` works as it does for a tree, and `activated` is a path to an `ICommand` run with the item of each row the user opens, when it can run with it. A ReactiveUI command that takes nothing is run with nothing. `activated` can instead name a public method of the view model that takes the item, such as `"activated": "GoTo"` for `GoTo(Page page)`, which is called with the item of each row opened, as a WinForms ItemActivate handler is.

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

While the view is bound, each text the layout writes for a property that holds text people read follows the translation: labels, button and menu text, titles, headers, place holders, tool tips, messages, accessible names and the choices of a list. A field's own text, names, addresses and patterns are left as written, and so is text bound to the view model, which the view model translates itself. `"translate": ""` turns the project's translation off for one layout. A layout without a view model is never bound, so it keeps its text as written. Element properties that hold text people read are marked `[Localizable(true)]`.

## Commands

`{ "command": "Path" }` wires a signal to a view model `ICommand`, such as a ReactiveUI `[ReactiveCommand]`:

```json
{ "type": "Button", "text": "Save", "clicked": { "command": "Save" } },
{ "type": "Button", "text": "Close", "clicked": { "command": "Close", "parameter": { "bind": "SelectedTab" } } },
{ "type": "MenuItem", "text": "Zoom in", "activated": { "command": "Zoom", "parameter": 1.25 } }
```

The element is enabled only while `CanExecute` says the command can run, and follows `CanExecuteChanged`. It is disabled while the path gives no command, such as `SelectedTab.SaveCommand` with no tab open; only the title of a submenu stays as the layout sets it, so its menu still opens. Each signal runs the command when it can. `parameter` is a string, number or bool, or `{ "bind": "Path" }` for the path's latest value. A command with a typed `Execute`, as a ReactiveUI command has, gets a written value as the type it takes: `"hand"` names the `Hand` value of an enum, and `2` is a `double` for a command of `double`. A value that does not fit is reported. Without one, the command takes the signal's value when it has a typed `Execute` that takes it, as a ReactiveUI command does, and `null` otherwise.

A plain `ICommand` takes any value, so nothing can be checked until the app runs. A ReactiveUI command says which type it takes, and throws when it is run with another. The build checks those, in layouts and in C#:

| You write | What happens |
| --- | --- |
| A parameter or a signal's value of the type the command takes | It is accepted. |
| A value of another type, such as an `int` for a command of `double` | `HUI034` in a layout, `HUI107` in C#. Both are errors. |
| No value, for a command that cannot run without one | `HUI035` in a layout, `HUI108` in C#. Both are warnings. The command would get the type's default, such as `0`. |

## Icons

A control can show a picture before its label, or alone: the `ToolButton`, `Button`, `MenuButton`, `MenuItem`, `Icon` and `EmptyState` elements all take an `iconName`. The name is looked up in the icons of the screens that are open.

An icon is an SVG, a PNG or any picture the image codecs decode, such as JPEG, WebP, GIF, BMP, TIFF, AVIF, JPEG XL or QOI. A gzipped SVG (`.svgz`) works too.

### Baking

The build bakes every icon, so nothing converts a picture while the app runs. A project that references an end point package (`HyperPresentation.Platform.Linux`, `.Windows` or `.MacOS`) needs no setting: its layouts and the files they name are picked up, each icon is drawn at its sizes in the format the end point reads, and the result is embedded in the assembly as a resource. The end point's generator adds the registration, so each screen knows which icons it needs. A source file that is missing, empty or cannot be decoded, and an icon name the layout does not declare, fail the build with an error (`HPI001` to `HPI008`).

| End point | Back ends | Baked format |
| --- | --- | --- |
| Linux | Vulkan, and the managed CPU back end it falls back to | Rows packed to 4 bytes. One bake serves both back ends. |
| Windows | Direct3D 11 first; Direct3D 12, Vulkan and the CPU back end after it | Rows padded to the 256 byte pitch of a texture upload, so a level uploads as it is. Every back end reads rows as the table gives them, so the fallbacks read the same bake. |
| macOS | Metal | Rows padded to 16 bytes. |

The formats were chosen from each framework's upload rules and have not been timed on real GPUs.

A mask (an SVG drawn in the control's colour) is baked as 8-bit coverage. Anything else is baked as premultiplied BGRA. A baked icon is one resource named by its identity, so a screen that shares an icon with another holds it once, and the loader reads it in place from the assembly's image without copying it.

```json
{
  "class": "MyApp.Views.EditorView",
  "viewModel": "MyApp.ViewModels.EditorViewModel",
  "icons": {
    "save": { "file": "Icons/save.svg" },
    "logo": { "file": "Assets/logo.png" },
    "avatar": { "file": "Assets/avatar.png", "kind": "bitmap", "sizes": [32, 64] }
  },
  "root": {
    "type": "ToolBar",
    "children": [
      { "type": "ToolButton", "iconName": "save", "accessibleName": "Save", "glyph": "check" },
      { "type": "ToolButton", "iconName": "avatar", "accessibleName": "Account" },
      { "type": "Button", "text": "Help", "iconSource": { "file": "Assets/help.svg" } }
    ]
  }
}
```

Each entry of `icons` has a `file`, from the layout's folder, and may have:

| Member | Meaning |
| --- | --- |
| `kind` | `auto` (the default) finds out from the bytes, `svg` or `bitmap` says what they are. |
| `tint` | `true` bakes the icon as a mask drawn in the control's text colour, so it follows the theme and a disabled control's colour. `false` bakes it as it is, with `currentColor` in an SVG taking the text colour. Without it an SVG is a mask and a picture is drawn as it is. |
| `tone` | A name the app chooses for the colour the mask is drawn in, such as `"danger"`. The theme's `ControlPalette.Tones` gives each name its colour; a name it does not give, and a disabled control, use the text colour. |
| `sizes` | The sides to bake, such as `[16, 24, 32]`. Without it the icon is baked at the exact sides the controls draw at, for the common display scales (1, 1.25, 1.5, 1.75, 2, 2.5 and 3), and at double that for large icons. A size that is not baked is drawn from the next size up. |
| `platforms` | Gives one end point or back end its own `file`, `kind`, `tint` or `sizes`, such as `{ "Windows": { "file": "mark-windows.svg" } }`. What a platform does not give is the icon's own. |

A folder named for an end point beside the file does the same without the layout saying so: when `icons/mark.svg` is declared, `icons/Windows/mark.svg` is what Windows bakes.

An element's `iconSource` declares one icon for that element alone, written like an entry of `icons`, so the element needs no name for it. It is for elements that have an `iconName`; `icon` is not used because a `ToolButton` and a `MenuItem` already have an `icon` for an app-owned `IToolIcon`.

### Platforms and opting out

An end point package bakes for its own end point. A library that several end points share, such as one holding the layouts of the Linux, Windows and macOS apps, references `HyperPresentation.Controls` and `HyperPresentation.Icons.Baking` and no end point package. It is baked for every end point, and each window takes the format its back end reads. A project that needs more than its packages give adds items: `<HyperPresentationBakePlatform Include="Windows" />`. An item names an end point (`Linux`, `Windows`, `MacOS` or `Browser`) or a back end (`Vulkan`, `Cpu`, `Direct3D11`, `Direct3D12` or `Metal`). Back ends that read the same format give the same bake, and so does `Browser`, whose WebGPU and WebGL 2 back ends read the format baked for `Linux`.

Baking is on by default. A project that really wants to load its icons itself sets `<HyperPresentationBakeIcons>false</HyperPresentationBakeIcons>`. Only the exact value `false` opts out. `true`, `1`, or any other value, bakes. A project that opts out writes a `private static` method `BakedIcons()` in each screen's class itself, with `RuntimeIcons` from the `HyperPresentation.Icons` package, which it references itself and which converts the files when asked and never otherwise. A project that bakes carries none of that: the build task lives in the `HyperPresentation.Icons.Baking` package, which holds build files only, so neither it nor MSBuild nor the original pictures are in the app's output.

### Screens and memory

A window owns an `IconSet`. A screen is the top element of a layout, and a view a `ContentViewSlot` shows is one too. While a screen is on show, it holds a lease on the set for the icons it names, and the set loads each icon once however many screens use it. A screen is on show when it is in the window and neither it nor any panel above it is hidden (`isVisible: false`). When a screen is hidden, taken out of its panel (`Panels.Remove`) or disposed, its lease is released and an icon nothing else needs is evicted, with the surfaces drawn from it. Showing it or adding it again loads its icons again. Nothing of the screen stays behind. There is no cache timeout: icons are let go at once. Each icon is drawn from a surface kept for its size and colour, which the window releases with its other cached surfaces. Icons are checked and drawn on the window thread.

## Long text

A `BlockList` shows text of any length as a list of blocks, each a paragraph or a heading, and draws only what is on screen. Blocks come from an `IBlockSource` the view model supplies: it reports how many blocks there are and loads them a group at a time with `LoadAsync`. The list asks for the groups near the screen, cancels a request whose group is no longer near, and drops groups far behind, so a book of any size costs the same to show. A group that fails to load is logged and left blank; the rest of the list keeps working. `ListBlockSource` is a source over blocks already in memory. A block is a `TextBlock(text, headingLevel)`, with heading level 0 for a paragraph and 1 to 6 for a heading.

```json
{
  "class": "MyApp.Views.ReaderView",
  "viewModel": "MyApp.ViewModels.ReaderViewModel",
  "root": {
    "type": "BlockList",
    "grow": 1,
    "label": "Chapter one",
    "source": { "bind": "Text" },
    "fontFamily": "serif",
    "fontSize": 18,
    "lineSpacing": 1.6,
    "paragraphSpacing": 0.8,
    "maxLineChars": 66,
    "paper": "#FFF8F0E0",
    "ink": "#FF2B2118",
    "dimming": 0.6,
    "highlights": { "bind": "Matches" },
    "current": { "bind": "Selected", "mode": "twoWay" },
    "firstVisible": { "bind": "Position", "mode": "twoWay" },
    "chosen": "Open"
  }
}
```

| Member | Meaning |
| --- | --- |
| `source` | The `IBlockSource`. Replacing it starts the list again from the top. |
| `label` | The list's accessible name. |
| `fontFamily`, `fontSize` | The face (`sans`, `serif` or `mono`) and size in points. Size 0, the default, is the window's own text size. |
| `lineSpacing`, `paragraphSpacing` | The distance from one line to the next, and the space after a block, as multiples of the line height. |
| `maxLineChars` | The most characters a line holds, so a wide window does not give lines too long to follow. 0, the default, uses the whole width. |
| `paper`, `ink` | The background and text colours as `#AARRGGBB`. 0, the default, uses the window's colours. |
| `dimming` | From 0 to 1: how far the blocks that are not current fade towards the paper, so the eye stays on one block. 0, the default, fades nothing. |
| `highlights` | A list of `TextHighlight(block, start, length)` that mark runs of characters, such as search matches. They are drawn behind the text and the list does not change them. |
| `current` | The block the keyboard is on, or -1 for none. Two-way binding reports only the user's moves, and setting it from code scrolls it into view. |
| `firstVisible` | The first block on screen. Two-way binding reports only the user's scrolling, and setting it scrolls the list to that block. |
| `chosen` | A signal with the block the user chose with Enter or a double click. |

Up, Down, Page Up, Page Down, Home and End move the current block, Enter chooses it and the wheel scrolls. A screen reader gets a list whose items are headings with their level, or list items with their position in the list. The list is a panel that holds its own drawing area, so add nothing to it.

A `RichLabel` takes the same `fontFamily`, `fontSize`, `lineSpacing`, `maxLineChars`, `paper`, `ink` and `highlights`, set with the same rules, so a label beside a list can match its type.

A plain `Label` draws one line and cuts it with an ellipsis when there is no room. Set `wraps` to true to break a long text at words, and `maxLineChars` to keep its lines easy to follow in a wide window. The text stays plain: nothing in it is read as a style or a link, so it is safe for text that comes from a file. A long `toolTip` wraps by itself.

```json
{ "type": "Label", "text": { "bind": "Question" }, "wraps": true, "maxLineChars": 70 }
```

## Text field input rules

A `TextField` can limit and shape what goes into it. The rules apply the same way to typing, pasting, edits from code (`Edit`) and text set from code (`Text`). A character that fails a rule is left out of what is typed or pasted, and the text keeps the caret and selection it had. If the whole edit is refused, nothing changes.

```json
{ "type": "TextField", "characterSet": "digits", "maxLength": 6 }
{ "type": "TextField", "mask": "(000) 000-0000", "characterSet": "digits" }
{ "type": "TextField", "casing": "upper", "allowedCharacters": "A-Z0-9\\-", "refusalMessage": "Use letters, digits and dashes" }
{ "type": "TextField", "editHandler": { "bind": "RefuseSpaces", "mode": "oneTime" } }
```

| Member | Meaning |
| --- | --- |
| `maxLength` | The most text elements the text holds. A text element is what a reader sees as one character, so a pair of characters such as an emoji, or a letter with an accent written as its own character, counts once. 0 or less for no limit. A mask fixes the length itself, so the limit waits while there is a mask. |
| `casing` | `none`, `upper` or `lower`. The invariant culture decides what each letter becomes, so the result is the same on every machine. |
| `characterSet` | A named set: `any`, `digits` (0 to 9), `letters` (letters of any script and the marks that join them), `lettersOrDigits`, `hexadecimal`, `decimalNumber` (digits, signs, separators and a space, as a number box takes) or `printableAscii`. |
| `allowedCharacters` | A list of characters and runs, such as `a-z0-9_`. A backslash makes the next character stand for itself, and a dash first or last is a dash. It applies as well as `characterSet`. |
| `refusalMessage` | The words a screen reader speaks when part of an edit is kept out. It is spoken once for each run of refused keys, so holding a key down is not read over and over. Empty uses plain words, such as "Only digits are allowed.", so set it in the reader's language. |
| `editHandler` | A `TextEditHandler` the view model gives. It runs after the mask and the rules, for each edit that changes the text. |

A character must pass the mask, the set and the list, in the case `casing` gives. Casing is applied first, so a field that makes capitals and allows `A-Z` takes a typed `a`. Text set from code is put through the same rules, as it is through a mask. A password field still never copies or cuts.

In C#, the handler gets a `TextEdit`: the text before, where the edit starts, how many characters it replaces, and the text after. `Inserted` is the part that goes in. It answers `TextEditVerdict.Accept`, `Refuse` or `Replace(text)`. A refusal leaves the text, caret and selection as they were. A replacement goes where the inserted text would have gone and is put through the mask and the rules too.

```csharp
public TextEditHandler RefuseSpaces { get; } = static (in TextEdit edit) =>
    edit.Inserted.Contains(' ') ? TextEditVerdict.Refuse : TextEditVerdict.Accept;
```

The helpers behind the rules are public for other elements and hosts: `TextInputRules` (`Allows`, `Elements`, `Room`, `Shape`), `CharacterRanges.Parse` for an allowed list, `TextEditing` and `ShapedInsert`. They allocate nothing on a key press.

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

With `view`, or with a layout whose view model fits the input, the input is shown in that view as a dialog over the window. A layout whose root is a `Dialog` is shown as it is; any other root is put in a new dialog. A `Button` with `"dialogAction": "accept"` or `"cancel"` closes it. So does the `Dialog`'s `dialogResult`, which a view model can drive when it decides itself, for example after checking a password: `"dialogResult": { "bind": "Answered" }` follows an `IObservable<bool>`, where `true` accepts and `false` cancels. The output is whether it was accepted for a `bool`, the input when it fits, the input's `Result` when it has one that fits, and the output type's default otherwise. A cancelled dialog has no value to give, so an output that is not a value type must be nullable, such as `string?`; the build reports HUI025 for one that is not.

With `"window": true` as well, the view opens in a window of its own beside the window that asks, rather than as a dialog over it: `{ "bind": "NewWindow", "window": true }` shows a second `MainViewModel` in a second main window. The window that asks must run in a `UiWindowGroup`, which opens the new window. The output is `true` for a `bool` once the user closes the window, and the input or its `Result` as for a dialog.

With `viewModel`, a new instance of that class is built from the input through its public constructor that takes the input, and its view is shown in the same way. This suits an input that is a plain request record and a view model that holds what the user types. Once accepted, the output is the built view model when it fits, or its `Result`; a cancelled dialog answers with the output type's default (so the output must be nullable, as above), and a `bool` output is whether it was accepted.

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

A string names a view model method that takes nothing or the signal's value, such as `void Open(TreeNode chapter)` or `void Order(TableSort sort)`. A method of two or more parameters takes the value's properties of the same names, so `"reorderRequested": "MoveTab"` reaches `void MoveTab(int fromIndex, int toIndex)`, and a view model needs no control types. `{ "bind": "Member" }` names an `IObserver<T>` member the values go to. The subscriptions belong to what `Bind` returns.

## The generated class

The generator writes, in the class the layout names:

- `Content`, the root element, built on first use;
- a property for each named element;
- `Bind(viewModel)`, which subscribes every binding and signal and returns one `IDisposable` that ends them all. Keep it and dispose it with the view; the HUI100 analyzer warns when a call's result is dropped.

A class with a `viewModel` also implements `IView<TViewModel>`, which is how views of view models are built and bound. `UiWindow.Show(window, view, viewModel, options, owned)` runs a view in a platform window: it attaches the tree, then binds it, so the `title` reaches the window, and ends the bindings when the window is disposed. Run a window with `UiWindow.Run`: it makes the window's `WindowSynchronizationContext` the thread's context, so work a view model posts, such as a ReactiveUI scheduler built on `SynchronizationContext.Current`, runs on the window's thread between frames.

An app with more than one window runs them on one thread in a `UiWindowGroup`. Give it a function that opens a platform window, such as `() => LinuxPlatform.Open(appId, preference)`, and attach the first window with `group.Attach(window, view.Content, options, owned)` in place of `UiWindow.Attach`. Views the layouts open with `"window": true` then open alongside it. Every window shares one `WindowSynchronizationContext`, and a post wakes each of them. `group.Run()` reads every window's events until the windows the app attached close, then closes the ones the group opened. `group.Restyle(options)` restyles every window and keeps each window's own title. A title or full screen state a layout gives before its tree is in a window waits for the window, so a view bound before it is opened still shows its title and covers the screen.

`fullScreen` goes one way, from the view model to the window. A person who leaves full screen with the desktop's own shortcut does not change the view model, so give the view its own way out, such as a key binding that sets the property to `false`.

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

The platform layers report Command as `KeyModifiers.Control` on macOS, so a menu item's `shortcutModifiers` of `control` means the shortcut key everywhere. Name more than one key with commas, such as `control, shift`; any `[Flags]` enum takes its names this way. A menu item with a `shortcutKey` and no `shortcut` text writes its label the platform's way. List a dialog's buttons once in a `DialogButtons` row and each platform orders them as its own.

### Which keys choose a menu item

A menu item's shortcut works from anywhere in the window, with these rules:

- A function key, F1 to F12, alone or with Shift, chooses its item whichever control has the keyboard. Shift+F10 opens the context menu of a control that has one first.
- A key that writes no character, such as Delete, Escape, Enter, the arrows or Insert, alone or with Shift, chooses its item only when the control with the keyboard, an open popup and an open dialog did not use it. A text field keeps Delete, and a dialog keeps Escape.
- Letters, digits, Space and punctuation need Control or Alt, so they still type.
- A text input keeps the Control keys it edits with: Control with A, C, X or V, and Control or the platform's word key with the arrows, Home, End, Backspace and Delete. Other shortcuts, such as Control+S, Control+Z and Control+F, work while typing.
- An item that is disabled or hidden does not use the key. A shortcut field records every key, and an open menu or list keeps every key.

## Diagnostics

Mistakes are reported at their line and column in the layout:

| Rule | Severity | Problem |
| --- | --- | --- |
| HUI001 | error | The layout is not JSON. |
| HUI002 | error | `class` is missing or not a class name. |
| HUI003 | error | The element type is unknown. |
| HUI004 | error | The property is unknown, read-only, or not a signal. |
| HUI005 | error | The value does not fit the property's type: a date that is not a real ISO date, a colour that is not a hex code, a tree item without text, an object member the type does not have, or a `method` or `translate` that names no method of the right shape. |
| HUI006 | error | An element name is used twice. |
| HUI007 | error | An element name cannot be a property of the class. |
| HUI008 | error | The view model type is not found. |
| HUI009 | error | The view model has no such member. |
| HUI010 | error | A binding's type does not fit the property. |
| HUI011 | error | A binding cannot be two-way: the member cannot be written, or the property reports no user changes. |
| HUI012 | error | A signal cannot reach its method or observer. |
| HUI013 | error | `children` on an element that is not a panel. |
| HUI014 | error | A binding in a layout with no `viewModel`. |
| HUI015 | warning | A bound member is not observable, so it is read once. A text or a value that cannot change, such as a record's property, is not reported. |
| HUI016 | error | An enum has no member of that name. |
| HUI017 | error | The element type is abstract or has no constructor without parameters. |
| HUI018 | error | The layout has no `root`. |
| HUI019 | error | Two layouts build the same class. |
| HUI020 | error | The project does not reference HyperPresentation.Controls. |
| HUI021 | warning | The layout has a member the format does not know. |
| HUI022 | error | No layout in the project shows the view model type a view binding or interaction needs. |
| HUI023 | error | A `command` path does not give an `ICommand`. |
| HUI024 | error | An `itemViews`, `itemTree` or `itemList` path, or an `itemTree` item's `children`, does not give an `IEnumerable<T>` of the items. |
| HUI025 | error | An interaction member has no `RegisterHandler` of the right shape, its output does not fit a file chooser, or its output cannot be null where an answer can have no value. |
| HUI026 | error | `itemViews` or `contentView` on an element that is not a panel, or on a panel that also has `children` or another view binding. |
| HUI027 | error | Two layouts bind the same view model, so a view binding must name one with `view`. |
| HUI028 | error | A member comes after one that needs it: see [Member order](#member-order). |
| HUI029 | warning | A value is outside the limits its property declares, so the element would not keep it. |
| HUI030 | error | A member of the layout, an element, a binding or a signal is written twice. |
| HUI031 | warning | Values contradict each other: a `minimum` above its `maximum`, `lower` above `upper`, a `value` outside them, a number above its `...Count`, a `selectedIndex` past the items or children, or a signal with both `command` and `bind`, or a `parameter` with no `command`, or a member that differs from the one its `Compare` attribute names. |
| HUI032 | warning | A member marked `Required` is not written. |
| HUI033 | info | A value could not be checked against its `RegularExpression` pattern. The message says why. |
| HUI034 | error | A ReactiveUI command is given a value of a type it does not take, which throws when the command runs. |
| HUI035 | warning | A ReactiveUI command that needs a value is given none. |
| HUI104 | warning | A pattern to be compiled ahead is not supported, so it never judges a value. |
| HUI100 | warning | The result of `Bind` is dropped, so the bindings are never disposed. |
| HUI101 | warning | C# gives a constant outside the limits a property or parameter declares. |
| HUI102 | warning | C# adds an element that already has a place in a tree, which throws. |
| HUI103 | info | A C# constant could not be checked against its `RegularExpression` pattern. The message says why. |
| HUI107 | error | C# gives a ReactiveUI command to a signal whose value is of a type the command does not take. |
| HUI108 | warning | C# gives a ReactiveUI command that needs a value to a signal that carries none. |

The limits are the `System.ComponentModel.DataAnnotations` attributes on the properties and parameters themselves, so a project's own elements are checked the same way. A record or object written as a value is held to the attributes on its members and constructor parameters. In C#, a constant or a list written out is checked. Values only known at run time, such as bound values, are not checked.

| Attribute | What is checked |
| --- | --- |
| `Range` | The number, date or time is inside the range, including exclusive ends. |
| `StringLength`, `Length`, `MinLength`, `MaxLength` | The length of a text or a list. |
| `Required` | A value is written, is not `null`, and a text is not blank unless `AllowEmptyStrings`. A binding counts. |
| `AllowedValues`, `DeniedValues` | The value is, or is not, one of those listed. |
| `EnumDataType` | A text or number is a member of the enum. |
| `Compare` | Two literals written for the two members are equal. |
| `Url`, `EmailAddress`, `Phone`, `CreditCard`, `Base64String`, `FileExtensions` | The text passes the attribute's own test. |
| `RegularExpression` | The whole text matches, as the attribute applies it; an empty text passes. See [Patterns](#patterns). |
| `Display` | Its name and description go into the schema and the element reference. |

Other attributes in that namespace are not checked. `DataType`, `DisplayFormat`, `UIHint`, `FilterUIHint` and the other display hints accept every value. `CustomValidation` and your own `ValidationAttribute` classes are code that only runs in your program. `Key`, `Timestamp`, `ConcurrencyCheck`, `Editable` and the mapping attributes describe data storage, not values.

### Patterns

The build does not run a pattern with .NET's `Regex`. It uses `HyperPresentation.Core.Patterns`, a small matcher you can use in your own code too:

```csharp
var pattern = PatternCompiler.Compile("[A-Z]{2}-\\d{2,4}", token);
var result = PatternMatcher.Match(pattern, "AB-123", token);
```

`result.Outcome` is `Matched`, `NotMatched` or `NotChecked`. `NotChecked` comes with a reason and is never a mismatch. Compile a pattern once and share it: threads may. Compiling only reads the pattern. The first match builds no table. From the second, a table of states grows as values need it, a few states each time, so no one match pays to build all of it. Matching never backtracks, and allocates nothing for states the table already has.

For a pattern known when you build, let the source generator write the whole table into your program, so nothing is compiled or built when it runs. Mark a static partial `TextPattern` property:

```csharp
public static partial class Patterns
{
    [RegularExpression("[A-Z]{2}-\\d{2,4}")]
    public static partial TextPattern PartNumber { get; }
}
```

A pattern the matcher does not support is reported as HUI104. One with more than 1,024 states, or that tells more than 63 kinds of character apart, gets no written table and is compiled when first used.

| Supported | Not supported |
| --- | --- |
| Characters and escaped punctuation; `\t \n \r \f \v \a \e \xHH \uHHHH` | Backreferences (`\1`, `\k`), `\G`, `\c`, octal escapes |
| `.`, `[...]` with runs and `^`; `\d \D \w \W \s \S`; `\p{...}` and `\P{...}` for general categories | Named Unicode blocks such as `\p{IsGreek}`, taking one set from another |
| `^ $ \A \Z \z \b \B` | Lookarounds, atomic groups, conditions, balancing groups |
| Groups `( )`, `(?: )`, `(?<name> )`, `(?'name' )`; `\|` | Inline options and comments |
| `* + ? {n} {n,} {n,m}` and their lazy forms | A repetition of a choice of count over something that can match nothing, such as `(a?)*` |
| | Any repetition in a pattern with `\B`, or a lazy one in a pattern with `\b`: .NET's own answer differs from what the pattern says |

The usual limits (`PatternLimits.Default`) are 512 characters of pattern, 2000 instructions once repetitions are written out, 32 groups inside one another, a repeat count of 1000, 4,000,000 matching steps and 250 milliseconds. Pass your own `PatternLimits` to change them.

A value that is not text is checked only when its text is the same in every culture: a truth value or a whole number.
