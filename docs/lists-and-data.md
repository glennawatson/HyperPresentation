# Lists, tables and trees

| Your data is | Use |
| --- | --- |
| A list of names | [`ListView` with `itemList`](#a-list-of-your-items) |
| A list to choose one from in a form | [`ComboBox` with `itemList`](#a-drop-down-list) |
| Rows and columns | [`Table` with `itemList`](#a-table) |
| Pictures with captions | [`TileView` with `itemList`](#pictures-with-captions) |
| Items inside items | [`TreeView` with `itemTree`](#a-tree) |
| Rows that each need buttons, icons or several lines | [`ScrollView` with `itemViews`](#rows-with-their-own-layout) |
| Long, slow or endless | [Any of them, with a lazy source](#long-slow-and-endless-lists) |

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

- `bind` is the items. [The type of the member](#where-items-come-from) says how they are read.
- `text` is the member that gives each row's words. It is read when the row first comes into view.
- `selected` keeps the chosen row and a view model member in step, both ways. An item that arrives later is chosen when it does.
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

## A table

A `Table` takes `cells`: the members that give each column's text, in the order of `columns`.

```json
{
  "class": "Music.Views.LibraryView",
  "viewModel": "Music.LibraryModel",
  "root": { "type": "Table", "accessibleName": "Library", "columns": [ "Title", "Artist", "Length" ],
    "itemList": { "bind": "Songs", "cells": [ "Title", "Artist", "Music.LibraryModel.Duration" ], "selected": "Current", "activated": "Play" },
    "sorted": "Sort" }
}
```

```csharp
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed class LibraryModel
{
    public BehaviorSignal<IReadOnlyList<Song>> Songs { get; } = new([]);

    public BehaviorSignal<Song?> Current { get; } = new(null);

    public static string Duration(Song song) => song.Length.ToString("m\\:ss");

    public void Play(Song song) { }

    public void Sort(TableSort sort) =>
        Songs.OnNext([.. Songs.Value.OrderBy(song => sort.Column == 0 ? song.Title : song.Artist)]);
}
```

A cell, like `text`, names a member of the item or a static method that takes it. The person can drag a heading's edge to size a column. `sorted` says which heading they pressed. You sort the items and give them back.

A table of plain text takes `rows` in place of `itemList`: a list of rows, each a list of cells.

## Pictures with captions

A `TileView` takes `image`, the member that gives an `ImagePixels`.

```json
{
  "class": "Music.Views.AlbumsView",
  "viewModel": "Music.AlbumsModel",
  "root": { "type": "TileView", "accessibleName": "Albums",
    "itemList": { "bind": "Albums", "text": "Name", "image": "Cover", "selected": "Current", "activated": "Open" } }
}
```

```csharp
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed record Album(string Name, ImagePixels? Cover);

public sealed class AlbumsModel
{
    public BehaviorSignal<IReadOnlyList<Album>> Albums { get; } = new([]);

    public BehaviorSignal<Album?> Current { get; } = new(null);

    public void Open(Album album) { }
}
```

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

The items under an item become rows when the person opens it. `children` is read for the items that show, to know which of them can be opened. When it is a collection that reports changes, the tree follows it.

## Where items come from

`itemList`, `itemTree`, its `children` and `itemViews` all take these. The type of the member is all you need to choose.

| The member is | What happens |
| --- | --- |
| A collection: `IEnumerable<T>`, an array, a list | It is shown. |
| `ObservableCollection<T>`, or anything with `INotifyCollectionChanged` | Its changes are followed. |
| `BindingList<T>`, or any `IBindingList` | Its changes are followed, as in WinForms. |
| `IObservable<IReadOnlyList<T>>`, or a property with change reports | Each new collection replaces the one before. |
| `IAsyncEnumerable<T>` | A page is read at a time, the next as the person nears the end. |
| `IObservable<T>` of single items | Each item is added as it arrives, from any thread. |
| `LazyItems<T>` or `VirtualItems<T>` | As [below](#long-slow-and-endless-lists), with members to bind for progress and failures. |

An `IAsyncEnumerable<T>` or `IObservable<T>` can itself come from a property or an observable. A new one, such as the next search, replaces the one before and ends it.

## Long, slow and endless lists

`ListView`, `Table`, `TileView` and `TreeView` draw only the rows in view, and read an item's text or picture only when its row comes into view. These sources load only the items too.

### Load as the person scrolls

Give the list an `IAsyncEnumerable<T>`. Nothing more is read until the person nears the end, so the source may be endless.

```json
{
  "class": "Music.Views.HistoryView",
  "viewModel": "Music.HistoryModel",
  "root": { "type": "ListView", "accessibleName": "History", "itemList": { "bind": "Played", "text": "Title" } }
}
```

```csharp
using System.Runtime.CompilerServices;

namespace Music;

public sealed class HistoryModel
{
    public IAsyncEnumerable<Song> Played { get; } = Read();

    private static async IAsyncEnumerable<Song> Read([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var lines = File.OpenText("history.txt");
        while (await lines.ReadLineAsync(cancellationToken) is { } line)
        {
            yield return new(line, string.Empty, TimeSpan.Zero);
        }
    }
}
```

A failure goes to the view's `onError`. To show progress or a button to try again, make the `LazyItems<T>` yourself. It also takes an `IObservable<T>`, or a method that reads a page, as a web service needs. An empty page is the end.

```json
{
  "class": "Music.Views.StoreView",
  "viewModel": "Music.StoreModel",
  "root": { "type": "Column", "children": [
    { "type": "Table", "grow": 1, "accessibleName": "Store", "columns": [ "Title", "Artist" ],
      "itemList": { "bind": "Songs", "cells": [ "Title", "Artist" ] } },
    { "type": "Label", "text": "Loading more songs…", "isVisible": { "bind": "Songs.IsLoading" } },
    { "type": "Button", "text": "Try again", "isVisible": { "bind": "HasFailed" }, "clicked": "TryAgain" }
  ] }
}
```

```csharp
using HyperPresentation.Core.Items;
using ReactiveUI.Primitives.Signals;

namespace Music;

public interface IStore
{
    ValueTask<IReadOnlyList<Song>> Read(int skip, int take, CancellationToken cancellationToken);
}

public sealed class StoreModel : IDisposable
{
    public StoreModel(IStore store)
    {
        Songs = new(store.Read, 50);
        Songs.PropertyChanged += (_, _) => HasFailed.OnNext(Songs.Error is not null);
    }

    public LazyItems<Song> Songs { get; }

    public BehaviorSignal<bool> HasFailed { get; } = new(false);

    public void TryAgain() => Songs.LoadMore();

    public void Dispose() => Songs.Dispose();
}
```

The list ends what it made from a stream of yours. A `LazyItems<T>` you made is yours to dispose.

### Show items as they arrive

Give the list an `IObservable<T>` of single items, such as the results of a search. They may arrive on any thread. The list adds them in batches, so a fast source does not hold up the window.

```json
{
  "class": "Music.Views.SearchView",
  "viewModel": "Music.SearchModel",
  "root": { "type": "ListView", "accessibleName": "Results", "itemList": { "bind": "Results", "text": "Title", "selected": "Current" } }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Music;

public sealed class SearchModel
{
    public BehaviorSignal<IObservable<Song>?> Results { get; } = new(null);

    public BehaviorSignal<Song?> Current { get; } = new(null);

    public void Search(IObservable<Song> found) => Results.OnNext(found);
}
```

### Jump anywhere in a list of known length

`VirtualItems<T>` is for a long list whose length you know. The scroll bar shows the full length at once. A page is read when one of its rows comes into view, and its rows are empty until then.

```json
{
  "class": "Music.Views.ArchiveView",
  "viewModel": "Music.ArchiveModel",
  "root": { "type": "ListView", "accessibleName": "Archive", "itemList": { "bind": "Songs", "text": "Title" } }
}
```

```csharp
using HyperPresentation.Core.Items;

namespace Music;

public sealed class ArchiveModel(IStore store, int count)
{
    public VirtualItems<Song> Songs { get; } = new(count, store.Read);

    public void Changed(int newCount) => Songs.Reload(newCount);
}
```

### Add more yourself

`endNeared` runs a method or command each time the person nears the end. Add the next items to your own collection. It also runs when an empty list is first shown, so it can load the first items too.

```json
{
  "class": "Music.Views.ChartsView",
  "viewModel": "Music.ChartsModel",
  "root": { "type": "ListView", "accessibleName": "Charts", "itemList": { "bind": "Songs", "text": "Title" },
    "endNeared": "LoadMore", "loadAheadRows": 20 }
}
```

```csharp
using System.Collections.ObjectModel;

namespace Music;

public sealed class ChartsModel
{
    public ObservableCollection<Song> Songs { get; } = [];

    public void LoadMore()
    {
        var first = Songs.Count + 1;
        for (var place = first; place < first + 50; place++)
        {
            Songs.Add(new($"Number {place}", string.Empty, TimeSpan.Zero));
        }
    }
}
```

It runs once for each length of the list. `loadAheadRows` is how many rows before the end it runs; without it, that is as many as are in view. `ListView`, `Table`, `TileView`, `TreeView`, `ComboBox` and `ScrollView` have `endNeared`.

### Load the branches of a tree

`children` takes the same sources. A branch that is still loading has a row that says so. Set its words with `loadingText`.

```json
{
  "class": "Music.Views.DiskView",
  "viewModel": "Music.DiskModel",
  "root": { "type": "TreeView", "accessibleName": "Disk", "loadingText": "Reading the disk…",
    "itemTree": { "bind": "Roots", "text": "Name", "children": "Inside" } }
}
```

```csharp
namespace Music;

public sealed class DiskFolder(string path)
{
    public string Name { get; } = Path.GetFileName(path);

    public IEnumerable<DiskFolder> Inside => Directory.EnumerateDirectories(path).Select(static inside => new DiskFolder(inside));
}

public sealed class DiskModel
{
    public IReadOnlyList<DiskFolder> Roots { get; } = [new(AppContext.BaseDirectory)];
}
```

When `selected` names an item that has not been read, the tree looks for it under every item whose `children` is a plain collection. It does not wait for lazy ones.

### A source of your own

Implement `ILazyItems<T>` and `INotifyCollectionChanged`. The list reads only the rows in view, and calls `LoadMore` near the end while `HasMore` is set.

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

Every row is a full set of controls, so this suits tens or a few hundred rows. With an `IAsyncEnumerable<T>` or `LazyItems<T>`, the next page of views is made as the person nears the end. Use a `ListView`, `Table` or `TileView` for thousands, and for `VirtualItems<T>`.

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

## In C#

The bindings are ordinary methods, so a view built in code has them too:

```csharp
var list = new ListView();
bindings.Add(ItemLists.Bind(list, Signal.Return<IEnumerable<Music.Song?>?>(model.Songs), static song => song.Title, onError));
bindings.Add(list.EndNeared.SubscribeSafe(_ => model.PlayCurrent(), onError));
```

`ItemSources.Pulled` and `ItemSources.Arriving` turn an `IAsyncEnumerable<T>` and an `IObservable<T>` into items for `ItemLists`, `ItemTrees` and `ItemViews`.

## Related pages

- [Views of view models](layouts.md#views-of-view-models)
- [Forms](forms.md)
- [Menus, tool bars and modes](menus-and-tool-bars.md)
