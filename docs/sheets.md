# Pages, slides and large pictures

`SheetView` shows a list of sheets: the pages of a document, slides, scans or the tiles of a map. Your app says how many sheets there are, how big each one is, and renders a piece of one when asked. The view does the scrolling, zooming, caching and drawing.

## Show some sheets

Write an `ISheetSource`, then give the view the source and a `SheetRenderer`. One renderer serves every view in the app, so make it once.

```csharp
using var renderer = new SheetRenderer(window.Platform.Backend.Surfaces);
var pages = new SheetView { Source = document, Renderer = renderer, Fit = SheetFit.Width, Grow = 1 };
```

In a layout, bind the same members:

```json
{
  "type": "SheetView",
  "grow": 1,
  "source": { "bind": "Pages" },
  "renderer": { "bind": "Renderer", "mode": "oneTime" },
  "zoom": { "bind": "Zoom" },
  "zoomChanged": { "command": "ReportZoomCommand" },
  "currentSheet": { "bind": "CurrentPage" },
  "currentSheetChanged": { "command": "ReportPageCommand" }
}
```

When a sheet changes, call `renderer.Forget(source.Id, sheet)`. When sheets are added, removed or resized, call `renderer.Forget(source.Id)`. Every view showing them draws again.

## Choose how the sheets are set out

| To show | Set |
| --- | --- |
| One sheet under the other | `arrangement` to `column` |
| Two sheets side by side, as an open book | `arrangement` to `spread`, or `coveredSpread` to keep the first alone |
| All sheets in one row | `arrangement` to `row` |
| As many as fit across, then the next row | `arrangement` to `wrapped` |
| One row at a time, as slides | `isPaged` to `true` |

With `isPaged`, the wheel and the keys first move through a sheet that is taller than the view. At its edge they turn to the next one. A touchpad turns one sheet for each wheel notch it scrolls, so it never flies past several.

### Show sheets turned

Set `rotation` to `clockwise`, `upsideDown` or `counterClockwise` to turn every sheet, such as pages that were scanned sideways. Points, marks and areas stay in the units of the sheet the way up your source has it, so your app does not turn anything itself.

Your `ISheetSource` draws what it is asked for: `SheetRender.Rotation` says how the part is turned, and its offsets are measured on the turned sheet. Keep giving the size of the sheet as it is.

A resize grip moves round with its sheet. `SheetGrips.Turned` tells you where it shows, so you can pick the pointer for it.

### Turn with an effect

`Turn` says how the view gets from one sheet to the next while `isPaged` is on. Set it from a view model, because most apps let people choose:

```csharp
view.Turn = new SheetTurn(SheetTurnEffect.Push, 0.4) { Direction = 180 };
```

The effects are fade, wipe, split, box, slide, blinds, dissolve, glitter, push, cover and uncover. The view turns at once while `UiWindowOptions.ReduceMotion` is on, which it is unless you change it. Keep effects short, and let people turn them off.

## Scroll by itself

Set `scrollSpeed` to pixels a second to let someone read without touching the keys. Set it to 0 to stop. At the end of the sheets the view stops and `scrollSpeedChanged` gives 0, so your button can go back to its normal state.

```json
"scrollSpeed": { "bind": "ReadingSpeed" },
"scrollSpeedChanged": { "command": "ReportReadingSpeedCommand" }
```

While motion is reduced the view moves a line at a time at the same speed and does not glide.

## Go to a place

`currentSheet` goes to the top of a sheet. To go to a place on one, such as a search match, set `goal`:

```csharp
// An area, a third of the way down the view.
Goal = new SheetGoal(Goal.Version + 1, default) { Area = new(match.Page, match.X, match.Y, match.Width, match.Height) };

// Where someone stopped reading: half way down the third sheet.
Goal = new SheetGoal(Goal.Version + 1, new SheetSpot(2, 0.5));
```

Change `Version` each time, so asking twice for the same place goes there twice. Set `IsGentle` to scroll only as far as it takes, as following a text caret needs.

`spotChanged` gives the place at the top of the view as it scrolls. Keep the last one and you can go back to it later, at any zoom.

`goal` never changes the zoom. Use `shownArea` to zoom in until an area fills the view.

## Let screen readers read the sheets

Sheets are pictures to a screen reader until you say what is on them. Give the view an `ISheetReader`:

```csharp
public sealed class PageReader(Document document) : ISheetReader
{
    public SheetReading? Read(int sheet) => new(
        document.TextOf(sheet),
        [.. document.BlocksOf(sheet).Select(block => new SheetReadingPart(block.IsHeading ? AccessibleRole.Heading : AccessibleRole.Paragraph, block.Text, block.Area)
        {
            HeadingLevel = block.Level,
        })]);
}
```

| Part of a reading | What it does |
| --- | --- |
| `Name`, `Description` | What the sheet is called, such as "Page 5 of 40", and a longer note. Without a name, the view's `label` is spoken |
| `Text` | The whole sheet, which people read by line, word and letter |
| `Parts` | Headings, links, fields and the like, which people jump between |
| `Caret`, `SelectionStart`, `SelectionEnd` | Where the text cursor and the selection are in `Text` |
| `FocusedPart` | The part with the keyboard, such as a field being filled in |

Set `IsUsable` on a part that can be pressed, then answer `Press` and `Focus`. Answer `MoveCaret` when your app has a text cursor. A magnifier follows a `caret` mark by itself.

Change `readingVersion` when the same sheet would read differently, such as when the caret moves or a field is filled in. `Read` is called only while a screen reader is running, and once for each sheet and version. All of these are called on the window thread.

## Take clicks and drags

| Signal | What it tells |
| --- | --- |
| `sheetClicked` | A click on a sheet |
| `spanChosen` | A drag over the sheets, while `pointerMode` is `choose` |
| `hovered` | Where the pointer is while nothing is dragged |
| `contextRequested` | Where a context menu is about to open |

Each gives a `SheetPoint`: the sheet, and how far across and down it in the sheet's own units. `Repeats` is 1 for a double click and 2 for a triple. `Held` has the modifier keys, so Shift can extend a selection.

Set `cursor` for what is under the pointer, such as `text` over text and `hand` over a link:

```csharp
[ReactiveCommand]
private void Hover(SheetPoint point) => Cursor = FindLink(point) is null ? PointerCursor.Arrow : PointerCursor.Hand;
```

With `pointerMode` at `pan`, a drag moves the sheets. With `choose`, people can still move them with the middle button or by holding Space. A drag held outside the view scrolls it, so a selection can go past what is on screen.

For keys, or to take a press before the view does, write an `ISheetOverlay`. It has a method for each kind of input: `KeyDown`, `PointerDown`, `PointerMoved`, `PointerUp` and `PointerCancelled`. Write only the ones you need. Return `true` from `KeyDown`, `PointerDown` or `PointerMoved` when you used the input, so the view does not. An overlay that draws nothing can leave `Paint` out.

```csharp
public sealed class EditingKeys(Editor editor) : ISheetOverlay
{
    public bool KeyDown(in KeyInput key) => key.Key == Key.Delete && editor.RemoveChosen();
}
```

## Mark things on the sheets

`marks` is a list of `SheetMark`. Each has a sheet, a place in the sheet's units, and a kind:

| Kind | Use it for |
| --- | --- |
| `Found`, `Current` | Search matches, and the one in hand |
| `Outline`, `Ellipse`, `Line`, `Fill` | Shapes being drawn |
| `Handles` | A chosen object that can be resized |
| `Caret` | Where typing goes |
| `Underline`, `Surround` | The line being read, and dimming all the rest |
| `Label` | A short text in a box, such as a length being measured |
| `Text` | Text that grows and shrinks with the sheet, such as a name being placed on it |
| `Picture` | An `ImagePixels`, such as a stamp being placed |

Marks use the theme's colours, so they stay readable in every theme. Set `Color` (0xAARRGGBB) or `Thickness` when the person chose them, such as for a pen. Do not let colour be the only difference between two marks.

```csharp
Marks =
[
    new(page, box.X, box.Y, box.Width, box.Height, SheetMarkKind.Handles),
    new(page, box.X, box.Bottom + 4, 0, 0, SheetMarkKind.Label) { Text = "12.5 mm" },
];
```

`SheetGrips` does the sums for resizing. `SheetGrips.At` finds the grip under a point, and `SheetGrips.Drag` gives the new area as it moves.

## Show rulers and a grid

`GridSpacing` draws a grid every so many sheet units. `Ruler` draws rulers along the top and left edges, measured from the sheet in the middle of the view. You give the labels, so any unit works:

```csharp
view.GridSpacing = 18;
view.Ruler = new SheetRuler(72, 8, ["0 in", "1 in", "2 in", "3 in"]);
```

## Help people who use a screen reader

Set `label` to the document's title. The view reports the sheet people are on as it changes. Marks are drawn only, so put what they mean in text as well, such as a list of the matches beside the view. See [accessibility](accessibility.md).
