# Lists, tables and trees

| Your data is | Use |
| --- | --- |
| A list of names | [`ListView` with `itemList`](#a-list-of-your-items) |
| A list to choose one from in a form | [`ComboBox` with `itemList`](#a-drop-down-list) |
| Rows that each need buttons, icons or several lines | [`ScrollView` with `itemViews`](#rows-with-their-own-layout) |
| Rows and columns | [`Table`](#a-table) |
| Items inside items | [`TreeView` with `itemTree`](#a-tree) |

`ListView`, `Table` and `TreeView` draw only the rows you can see, so long lists stay fast.

## A list of your items

```json
{
  "class": "Music.Views.SongsView",
  "viewModel": "Music.SongsModel",
  "root": { "type": "Column", "children": [
    { "type": "ListView", "grow": 1, "accessibleName": "Songs",
      "itemList": { "bind": "Songs", "text": "Title", "selected": "Current", "activated": "Play" } },
    { "type": "EmptyState", "title": "No songs yet", "message": "Add a folder to start.", "isVisible": { "bind": "IsEmpty" } }
  ] }
}
```

```csharp
using System.Collections.ObjectModel;
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed record Song(string Title, string Artist, TimeSpan Length);

public sealed class SongsModel
{
    public ObservableCollection<Song> Songs { get; } = [];

    public BehaviorSignal<Song?> Current { get; } = new(null);

    public BehaviorSignal<bool> IsEmpty { get; } = new(true);

    public void Play(Song song) { }

    public void PlayCurrent() { }
}
```

- `bind` is the list. An `ObservableCollection<T>` is followed as it changes.
- `text` is the member that gives each row's words.
- `selected` keeps the chosen row and a view model member in step, both ways.
- `activated` runs when the person opens a row with Enter or a double click. It names a method that takes the item, or a command.

Say something when a list is empty. An `EmptyState` tells the person what to do next.

## A drop-down list

A `ComboBox` takes `itemList` too. Its rows are chosen but not opened, so it has no `activated`.

```json
{
  "class": "Music.Views.DevicesView",
  "viewModel": "Music.DevicesModel",
  "root": { "type": "ComboBox", "accessibleName": "Play on",
    "itemList": { "bind": "Devices", "text": "Name", "selected": "Device" } }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed record Device(string Name);

public sealed class DevicesModel
{
    public BehaviorSignal<IReadOnlyList<Device>> Devices { get; } = new([]);

    public BehaviorSignal<Device?> Device { get; } = new(null);
}
```

When the choices are fixed, use `items` and `selectedIndex` instead. `selectedIndex` can be bound two-way to an enum whose members are in the same order.

## Rows with their own layout

With `itemViews` each item is shown by the layout whose `viewModel` fits it. Different types of item can have different layouts.

```json
{
  "class": "Music.Views.QueueView",
  "viewModel": "Music.QueueModel",
  "root": { "type": "ScrollView", "children": [
    { "type": "Column", "spacing": 4, "itemViews": { "bind": "Entries" } }
  ] }
}
```

```json
{
  "class": "Music.Views.QueueEntryView",
  "viewModel": "Music.QueueEntry",
  "root": { "type": "Row", "children": [
    { "type": "Label", "text": { "bind": "Title" }, "grow": 1 },
    { "type": "ToolButton", "glyph": "close", "toolTip": "Remove from the queue", "clicked": "Remove" }
  ] }
}
```

```csharp
using System.Collections.ObjectModel;

namespace Music;

public sealed class QueueModel
{
    public ObservableCollection<QueueEntry> Entries { get; } = [];
}

public sealed class QueueEntry(QueueModel queue, string title)
{
    public string Title { get; } = title;

    public void Remove() => queue.Entries.Remove(this);
}
```

Every row is a full set of controls, so this suits tens or a few hundred rows. Use a `ListView` or `Table` for thousands.

## A table

A `Table` takes its headings in `columns` and its cells in `rows`, as lists of text.

```json
{
  "class": "Music.Views.LibraryView",
  "viewModel": "Music.LibraryModel",
  "root": { "type": "Table", "accessibleName": "Library", "columns": [ "Title", "Artist", "Length" ],
    "rows": { "bind": "Rows" }, "selectedIndex": { "bind": "Row", "mode": "twoWay" }, "activated": "Play", "sorted": "Sort" }
}
```

```csharp
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed class LibraryModel
{
    private Song[] _songs = [];

    public BehaviorSignal<IReadOnlyList<IReadOnlyList<string>>> Rows { get; } = new([]);

    public BehaviorSignal<int> Row { get; } = new(-1);

    public void Show(Song[] songs)
    {
        _songs = songs;
        Rows.OnNext([.. songs.Select(static song => (string[])[song.Title, song.Artist, song.Length.ToString("m\\:ss")])]);
    }

    public void Play(int row) { }

    public void Sort(TableSort sort) => Show([.. _songs.OrderBy(song => sort.Column == 0 ? song.Title : song.Artist)]);
}
```

The person can drag a heading's edge to size a column. `sorted` says which heading they pressed. You sort the rows and give them back.

## A tree

```json
{
  "class": "Music.Views.FoldersView",
  "viewModel": "Music.FoldersModel",
  "root": { "type": "TreeView", "accessibleName": "Folders",
    "itemTree": { "bind": "Roots", "text": "Name", "children": "Folders", "selected": "Current" } }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed class Folder(string name, params Folder[] folders)
{
    public string Name { get; } = name;

    public IReadOnlyList<Folder> Folders { get; } = folders;

    public bool IsExpanded { get; set; }
}

public sealed class FoldersModel
{
    public BehaviorSignal<IReadOnlyList<Folder>> Roots { get; } = new([]);

    public BehaviorSignal<Folder?> Current { get; } = new(null);
}
```

A tree opens and closes rows with each item's `IsExpanded` when it has one. Use `expanded` to name another member. When you select an item from code, the rows above it open so it can be seen.

## Right click menus

Give the list a `contextMenu`. Select the row first, then act on the selection:

```json
{
  "class": "Music.Views.MenuSongsView",
  "viewModel": "Music.SongsModel",
  "root": { "type": "ListView", "itemList": { "bind": "Songs", "text": "Title", "selected": "Current" },
    "contextMenu": [
      { "type": "MenuItem", "text": "_Play", "clicked": "PlayCurrent" }
    ] }
}
```

## Related pages

- [Views of view models](layouts.md#views-of-view-models)
- [Forms](forms.md)
- [Menus, tool bars and modes](menus-and-tool-bars.md)
