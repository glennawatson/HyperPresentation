# Menus, tool bars and modes

Most desktop windows have a menu bar, one or two tool bars, the content, and a status bar. This page builds that window. Then it adds a second tool bar that changes with what the person is doing.

## A window with bars

Put the bars in a `Column` with no spacing or padding. They then meet the window's edges and each other.

```json
{
  "class": "Paint.Views.MainView",
  "viewModel": "Paint.MainModel",
  "icons": { "open": { "file": "Icons/open.svg" }, "save": { "file": "Icons/save.svg" } },
  "root": { "type": "Column", "spacing": 0, "padding": 0, "children": [
    { "type": "MenuBar", "children": [
      { "type": "MenuItem", "text": "_File", "children": [
        { "type": "MenuItem", "text": "_Open", "iconName": "open", "shortcutKey": "o", "shortcutModifiers": "control", "clicked": "Open" },
        { "type": "MenuItem", "text": "_Save", "iconName": "save", "shortcutKey": "s", "shortcutModifiers": "control", "clicked": "Save" }
      ] },
      { "type": "MenuItem", "text": "_View", "children": [
        { "type": "MenuItem", "text": "Show _status bar", "isCheckable": true, "isChecked": { "bind": "HasStatus", "mode": "twoWay" } }
      ] }
    ] },
    { "type": "ToolBar", "children": [
      { "type": "ToolButton", "text": "Open", "iconName": "open", "clicked": "Open" },
      { "type": "ToolButton", "text": "Save", "iconName": "save", "clicked": "Save" },
      { "type": "Separator" },
      { "type": "ToolButton", "text": "Draw", "isToggle": true, "isChecked": { "bind": "Work", "equals": "draw" }, "clicked": "Draw" },
      { "type": "ToolButton", "text": "Sign", "isToggle": true, "isChecked": { "bind": "Work", "equals": "sign" }, "clicked": "Sign" }
    ] },
    { "type": "ToolBar", "isVisible": { "bind": "Work", "equals": "draw" }, "accessibleName": "Drawing", "children": [
      { "type": "ToolButton", "text": "Pen", "clicked": "UsePen" },
      { "type": "ToolButton", "text": "Line", "clicked": "UseLine" },
      { "type": "Spacer" },
      { "type": "ToolButton", "text": "Done", "clicked": "Finish" }
    ] },
    { "type": "ToolBar", "isVisible": { "bind": "Work", "equals": "sign" }, "accessibleName": "Signing", "children": [
      { "type": "ToolButton", "text": "Place signature", "clicked": "PlaceSignature" },
      { "type": "Spacer" },
      { "type": "ToolButton", "text": "Done", "clicked": "Finish" }
    ] },
    { "type": "Canvas", "grow": 1, "accessibleName": "Picture" },
    { "type": "StatusBar", "isVisible": { "bind": "HasStatus" }, "children": [
      { "type": "Label", "text": { "bind": "Status" } }
    ] }
  ] }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Paint;

public enum Work
{
    View,
    Draw,
    Sign,
}

public sealed class MainModel
{
    public BehaviorSignal<Work> Work { get; } = new(Paint.Work.View);

    public BehaviorSignal<bool> HasStatus { get; } = new(true);

    public BehaviorSignal<string> Status { get; } = new("Ready");

    public void Open() { }

    public void Save() { }

    public void Draw() => Work.OnNext(Paint.Work.Draw);

    public void Sign() => Work.OnNext(Paint.Work.Sign);

    public void Finish() => Work.OnNext(Paint.Work.View);

    public void UsePen() => Status.OnNext("Drag to draw.");

    public void UseLine() => Status.OnNext("Drag from one end to the other.");

    public void PlaceSignature() => Status.OnNext("Click where the signature goes.");
}
```

## Modes

A mode is one value in your view model that says what the person is doing. HyperPresentation has no list of modes: you name your own. In the window above:

- `Work` holds the mode.
- A tool bar with `"isVisible": { "bind": "Work", "equals": "draw" }` shows only in that mode.
- A toggle with `"isChecked": { "bind": "Work", "equals": "draw" }` shows which mode is on.

A few habits make modes easy to follow:

- Keep the first bar the same in every mode, so people always find it.
- Put what only one mode needs in that mode's bar, and leave it out of the menus.
- End each mode's bar with a way out, such as **Done**.
- Say what to do next in the status bar.

When a mode needs more than a bar, show a view per mode. Give each mode a view model and a layout, then show the current one:

```json
{
  "class": "Paint.Views.TaskArea",
  "viewModel": "Paint.TaskAreaModel",
  "root": { "type": "Column", "spacing": 0, "contentView": "Task" }
}
```

```json
{
  "class": "Paint.Views.CropView",
  "viewModel": "Paint.CropTask",
  "root": { "type": "ToolBar", "children": [
    { "type": "Label", "text": "Drag to choose what to keep." },
    { "type": "Spacer" },
    { "type": "ToolButton", "text": "Crop", "clicked": "Crop" }
  ] }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Paint;

public sealed class TaskAreaModel
{
    public BehaviorSignal<object?> Task { get; } = new(null);

    public void StartCrop() => Task.OnNext(new CropTask());
}

public sealed class CropTask
{
    public void Crop() { }
}
```

The panel finds the layout whose `viewModel` fits the object. See [views of view models](layouts.md#views-of-view-models).

## Menus

| You want | Write |
| --- | --- |
| An access key | `_` before the letter: `"_File"`. The line under it shows while Alt is held. `__` is a plain underscore. |
| A shortcut | `shortcutKey` and `shortcutModifiers`, or `actionId` for one [people can change](key-bindings.md). |
| An option that is on or off | `isCheckable` with `isChecked`. |
| One choice of several | The same, with the same `group` on each item. |
| A line between items | `{ "type": "Separator" }`. One at either end, or beside another, is not drawn. |
| A heading over some items | `isHeading`. |
| A submenu | `children` inside the item. |
| A menu on a button | A `MenuButton` with `MenuItem` children. |
| A right click menu | `contextMenu` on any element. |

Keep each menu short. A command that has a button in a mode's bar seldom needs a menu item too, unless it also has a shortcut.

### Items from your data

A menu can show one item for each thing in a list, such as recent files:

```json
{
  "class": "Paint.Views.RecentMenu",
  "viewModel": "Paint.RecentModel",
  "root": { "type": "MenuBar", "children": [
    { "type": "MenuItem", "text": "_Recent", "itemViews": { "bind": "Files" } }
  ] }
}
```

```json
{
  "class": "Paint.Views.RecentItem",
  "viewModel": "Paint.RecentFile",
  "root": { "type": "MenuItem", "text": { "bind": "Name" }, "clicked": "Open" }
}
```

```csharp
using System.Collections.ObjectModel;

namespace Paint;

public sealed class RecentModel
{
    public ObservableCollection<RecentFile> Files { get; } = [];
}

public sealed class RecentFile(string name)
{
    public string Name { get; } = name;

    public void Open() { }
}
```

## Tool bars

- Give each button an icon and a `text`. With `"showText": false` only the icon is drawn, and the text is still read out and shown as the tip.
- A button alone with no text needs a `toolTip`.
- Buttons that do not fit move into a menu at the end of the bar. Set `"wrap": true` to use another row.
- A `Spacer` pushes what follows it to the end.
- A bar takes other controls too, such as a `ComboBox`, a `NumberBox` or a search field.

## In C#

The same window with [fluent methods](fluent-builders.md):

```csharp
var pen = new ToolButton().Text("Pen").OnClicked(_ => model.UsePen(), onError, bindings);
var page = new Column()
    .Spacing(0)
    .Children(
        new MenuBar().Children(new MenuItem().Text("_File").Children(new MenuItem().Text("_Open"))),
        new ToolBar().Children(pen, new Separator(), new ToolButton().Text("Line")),
        new StatusBar().Children(new Label().BindText(model.Status, onError, bindings)));
```

## Related pages

- [Messages and dialogs](messages-and-dialogs.md)
- [Key bindings](key-bindings.md)
- [Change how an app looks](theming.md)
