# Layout elements

Every element a `*.ui.json` layout can name, with the members it can set, bind or wire. A test writes this page from the element types, so it always matches them; see [layouts](layouts.md) for how values, bindings and signals are written.

## Accordion

A column of Expander sections of which only one is open at a time: opening one closes the one that was open, so the column stays short.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Avatar

A person or account shown as a circle: their picture, or without one the initials of their name on a colour picked from the name, so the same name always has the same colour.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `image` | binding to ImagePixels | The person's picture, or null to show their initials. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | The person's name, which gives the initials and the name a screen reader speaks. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Badge

A small rounded mark with a count or a word, such as "3" unread or "New", in the colour of its kind.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `information`, `success`, `warning`, `error` | The kind, which gives the colour: the accent for information. |
| `text` | text | The count or word. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Breadcrumb

The trail of places above the one the user is in, outermost first, such as folders or chapters: each earlier place is a link back, a chevron parts them, and the place the user is in ends the trail in strong text. Left and Right move between the places, Enter goes to one.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `activated` | signal of int | The places the user goes back to, by their place in Items. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The places, outermost first; the last is where the user is. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## BusyIndicator

Shows that work is under way with no known end: a ring of dots that turns while the window draws frames for it, or holds still when the look asks for reduced motion.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isActive` | true or false | Whether work is under way; an idle indicator draws nothing and asks for no frames. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | What the work is, for screen readers, such as "Loading pages". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Button

A push button.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `clicked` | signal of RxVoid | The presses, by pointer, Space or Enter. |
| `dialogAction` | `none`, `accept`, `cancel` | What a click does to the dialog the button is in, after the click is signalled. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph shown before the label, or alone for an icon button such as close or help; None for none. A glyph alone needs a tool tip, which readers speak. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isDefault` | true or false | Whether Enter presses this button wherever the keyboard is in the window. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## CalendarView

A month of days to choose a date from, its weeks starting on the culture's first day. The arrows move a day or a week, Page Up and Page Down a month, and Enter or Space chooses; the buttons either side of the month's name turn the page.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dateChanged` | signal of DateOnly | The dates the user chooses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `month` | ISO date | The month shown; any day in it will do. The first and last months there are show their neighbours, so the six-week grid fits. |
| `selectedDate` | ISO date | The chosen date, or null. Setting it from code signals nothing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Canvas

A box an app draws in itself, such as a document viewer's pages, placed in a layout like any element. The app's ICanvasContent draws straight into the frame and is offered the canvas's input first: a press it takes holds the pointer until release, for drags. The canvas takes the keyboard in Tab order and shows the focus ring around itself.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleContent` | binding to IAccessibleTree | The app-owned accessible tree mounted below this canvas, or null to detach it. |
| `content` | binding to ICanvasContent | What the canvas shows, or null for nothing. |
| `cursor` | `inherit`, `arrow`, `hand`, `cross`, `text`, `move`, `resizeAcross`, `resizeDown` | The pointer's shape over the canvas, which the content changes as it moves, such as a text beam over text. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isFocusable` | true or false | Whether the canvas takes the keyboard in Tab order. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `label` | text | What screen readers call the canvas, such as the open document's title. |
| `role` | `unknown`, `application`, `window`, `dialog`, `panel`, `group`, `button`, `checkBox`, `radioButton`, `toggleButton`, `edit`, `label`, `list`, `listItem`, `menu`, `menuBar`, `menuItem`, `scrollBar`, `slider`, `spinButton`, `tabList`, `tabItem`, `tree`, `treeItem`, `table`, `tableRow`, `tableCell`, `columnHeader`, `heading`, `paragraph`, `document`, `image`, `link`, `separator`, `toolBar`, `statusBar`, `progressBar`, `comboBox`, `landmark`, `toolTip`, `scrollPane`, `section`, `splitPane`, `calendar` | What screen readers take the canvas to be. |
| `scrollChanged` | signal of CanvasScrollState | Changes to the extent, viewport or clamped offset, reported on the UI thread. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Card

A raised box that holds one thing's details together, such as a recent document's name and date, on the view's own background.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Carousel

Shows one of its children at a time, as a flip view or a slide show does, with a strip under it: arrows to the previous and next child and a dot for each, or the position as numbers when there are more than twenty. Left and Right move through the children; it never moves on its own.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLooping` | true or false | Whether moving on from the last child goes to the first, and back from the first to the last. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number | The child shown, from 0 and kept within the children there are. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The children the user moves to. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## CheckBox

An option that is on or off.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `checkedChanged` | signal of bool | The changes the user makes, with the new value. Changes made from code are not signalled, so a binding never echoes. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isChecked` | true or false | Whether the option is on. Setting it from code signals nothing. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isIndeterminate` | true or false | Whether the box shows a mixed state, as one that sums up several options does when only some are on. Only code sets it; the user's next click turns it on. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ColorPicker

A set of named colour swatches to choose one from, as a radio set: a click or the arrow keys choose at once. The default set is twelve muted colours that sit well together; an app gives its own with Colors and ColorNames.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `colorChanged` | signal of uint | The colours the user chooses. |
| `colorNames` | list of text | The colours' names, which screen readers speak, in the same order. |
| `colors` | list of colours | The colours offered, as ARGB. |
| `columns` | whole number | The number of swatches in a row. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `selectedColor` | colour | The chosen colour, as ARGB; zero for none. Setting it from code signals nothing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Column

A panel that lays its children out top to bottom.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ComboBox

A choice of one item from a list that opens below the box.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the box offers each item of a view model collection, its text read through the member named, following the collection's changes, with the chosen item kept in step.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The items. |
| `selectedIndex` | whole number | The chosen item, or -1 for none. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The choices the user makes, with the chosen item. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## DatePicker

A date shown in the culture's short form, which opens a calendar under itself on a click, Space, Enter or Alt+Down. Choosing a day closes the calendar; Escape or a click elsewhere closes it unchanged.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `date` | ISO date | The date, or null for none. Setting it from code signals nothing. |
| `dateChanged` | signal of DateOnly | The dates the user chooses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `placeholder` | text | The text shown when there is no date. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Dialog

A modal dialog: a framed column of controls under a heading, shown over the window with ShowDialog. While it is open the window behind is dimmed and takes no input, the keyboard moves only among the dialog's controls, Enter presses its default button and Escape closes it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `closed` | signal of RxVoid | The signal that the dialog closed, by Escape, a button that closes it, or code. |
| `dialogResult` | true or false | The dialog's answer. Setting true accepts and closes a shown dialog, false closes it without accepting, and null leaves it open. A layout binds a view model's answer here, so the view model decides when its dialog is done, such as after checking a password. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `title` | text | The heading. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## DialogButtons

A dialog's buttons, at the right of their row and all as wide as the widest. The default button goes where the platform puts it: first on Windows and KDE, last on macOS and GNOME, so an app lists its buttons once and each platform reads them as its own.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `order` | `affirmativeFirst`, `affirmativeLast` | Where the default button goes. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## DockPanel

A panel that docks its children to its edges in order, as a window docks its toolbar, status bar and side panes: each child with a Dock side takes its own height or width along that edge of the room left, and the children with no side share what remains from top to bottom.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## EmptyState

What a view shows when it has nothing yet, such as no documents open: a large glyph, a title and a line of help, centred in the space, so the empty space reads as calm and intended rather than broken.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph over the title, or None. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `message` | text | The line of help under the title, such as "Drop a file here or press Ctrl+O". |
| `title` | text | The title, such as "No documents open". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Expander

A heading that shows or hides the controls under it, as a disclosure group does on macOS and an expander does on Windows and KDE.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The controls the expander shows when open.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `expandedChanged` | signal of bool | The changes the user makes, with the new value. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `header` | text | The heading the user clicks. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isExpanded` | true or false | Whether the controls under the heading show. Setting it from code signals nothing. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Grid

Children in rows of a fixed number of columns, filled across then down, as a settings form lays out labels and fields. Each column is as wide as its widest child and the last column takes the room left, so fields line up without any sizing.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The cells, filled across each row then down.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `columns` | whole number | The number of columns, from one to sixteen. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isUniform` | true or false | Whether every cell is the same size, as a uniform grid of tiles or buttons: each column as wide as the widest child and each row as tall as the tallest, sharing any room left evenly. Otherwise each column fits its widest child, each row its tallest, and the last column takes the room left, as a form of labels and fields does. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Group

A framed group of controls under a heading, laid out top to bottom, as a KDE group box.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `title` | text | The heading over the frame; empty for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Icon

A glyph on its own, such as beside a heading, at the size of the interface text's icons or twice that.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `description` | text | What the icon means, for screen readers; an icon without one is passed over as decoration. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLarge` | true or false | Whether the icon is twice the usual size. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ImageView

A picture, fitted inside its box without stretching and never drawn larger than its pixels, so it stays sharp. Its pixels go to the render backend once, and again only when the picture or the backend changes.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `description` | text | What the picture shows, which screen readers speak; empty marks a picture as decoration. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `frameVersion` | whole number | A number that changes with each new picture of Frames, which makes the view copy it. |
| `frames` | binding to IFrameSource | A picture that changes, such as video an app decodes itself, shown in place of Image; the view copies its latest picture now and each time FrameVersion changes. null shows none. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `image` | binding to ImagePixels | The picture, or null for none. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## InfoBar

A notice across a window or form, such as "The file was saved" or "No connection", tinted by its kind with a stripe along its start, so its tone does not rest on colour alone, and with a close button when the user may dismiss it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `closed` | signal of RxVoid | The signal that the user closed the notice; it hides itself as it closes. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isClosable` | true or false | Whether the notice has a close button. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `information`, `success`, `warning`, `error` | The kind of notice. |
| `message` | text | The message. |
| `title` | text | The heading, in strong text; empty for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## InkPad

A box the user draws in with a mouse, pen or finger, such as a pad for a handwritten signature. Each stroke from a press to its release is kept and signalled. The strokes are only drawn, never read, so a layout should offer another way to give the same answer, such as typing a name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `inkWidth` | number | The width of the ink in device pixels, from 1 to 32. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `strokeDrawn` | signal of InkStroke | The strokes the user finishes, each as it is let go. |
| `strokes` | binding to IReadOnlyList<InkStroke> | The strokes shown, oldest first. Setting them from code signals nothing, so a binding never echoes. |
| `text` | text | What the pad is for, for screen readers, such as "Draw your signature". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ItemSpinner

One choice from a short ordered list, stepped through with up and down arrows, such as a size or a day of the week. It takes the room of a number box and suits a list whose order matters more than seeing every choice at once.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `columns` | whole number | How many characters wide the spinner is. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `isWrapping` | true or false | Whether stepping past either end goes round to the other. |
| `items` | list of text | The choices, in order. |
| `selectedIndex` | whole number | The chosen item, or -1 for none. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The choices the user makes. |
| `text` | text | The label read to screen readers. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Label

Plain text.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `body`, `heading`, `hint`, `title`, `error` | The kind of text: body, heading or hint. |
| `text` | text | The text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Link

Text that acts when chosen, drawn in the link colour and underlined, as for "Learn more" or a web address.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `clicked` | signal of RxVoid | The times the link is followed, by pointer, Space or Enter. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `target` | text | The address the link stands for, which the app opens; HyperPresentation only passes it on. |
| `text` | text | The text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ListView

A list of text rows of which one can be chosen. Only the rows in view are measured and drawn, so a list of a hundred thousand items costs a frame no more than a list of ten.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the list shows a row for each item of a view model collection, its text read through the member named, following the collection's changes, with the selected item kept in step and a command run with each row opened.

| Member | Takes | Description |
| --- | --- | --- |
| `activated` | signal of int | The rows the user opens with Enter. |
| `checkedChanged` | signal of IReadOnlyList<int> | The checked rows each time the user checks or clears one. |
| `checkedIndices` | binding to IReadOnlyList<int> | The checked rows, in order. Setting them from code signals nothing. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isMultiSelect` | true or false | Whether each row has a check box, so several can be chosen: a click or Space turns the row's check over. The current row is still SelectedIndex. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The items. |
| `selectedIndex` | whole number | The chosen row, or -1 for none. Setting it from code signals nothing and scrolls nothing. |
| `selectionChanged` | signal of int | The choices the user makes, with the chosen row. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The rows shown when the list is measured. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Menu

A menu of items and separators shown where it is asked for, such as under the pointer for a right click, with ShowMenu, or as an element's ContextMenu.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The menu's items and separators.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `opened` | signal of IElement | The element each time the menu opens as a context menu on it: the element under the pointer or with the keyboard, which may be a child of the element the menu is set on. The signal comes before the menu shows, so items can be changed. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## MenuBar

A row of menu titles across the top of a window, each a MenuItem whose children are its menu. Alt or F10 opens the first menu from the keyboard, and the shortcut keys of its items work from anywhere in the window.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The menu bar's titles, each a MenuItem whose children are its menu.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |
| `wrap` | true or false | Whether menu titles flow to another row when the bar is too narrow. |

## MenuButton

A button that opens a menu of its children, the menu items and separators, under itself. As a split button it does its own action from its main part and opens the menu from the arrow at its end, as a Save button with Save As under it does.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `clicked` | signal of RxVoid | The presses of a split button's main part. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph before the label, or None. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isSplit` | true or false | Whether the button is a split button, with an action of its own beside the menu's arrow. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## MenuItem

One row of a menu, or a title of a MenuBar. Its children, more items and separators, are the menu it opens; an item with none is an action, or an option when it is checkable.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The menu's items and separators.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `checkedChanged` | signal of bool | The changes the user makes to a checkable item. |
| `clicked` | signal of RxVoid | The times the item is chosen. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph shown before the label when the item is not ticked, or None. |
| `group` | text | The set of choices the item belongs to, or empty for none. Choosing an item of a set ticks it with a dot and clears the others of its menu in the same set, as radio buttons do. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `icon` | binding to IToolIcon | The app-owned icon shown before the label when the item is not ticked, in place of Glyph. |
| `isCheckable` | true or false | Whether the item is an option that is on or off, which shows a tick when on. |
| `isChecked` | true or false | Whether a checkable item is on. Setting it from code signals nothing. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isHeading` | true or false | Whether the item is a heading over the items after it, which is never chosen or reached by the keys. |
| `isSeparator` | true or false | Whether the item is drawn as a line between groups of items, which is never chosen or reached by the keys, as a Win32 separator item is. It lets a menu built from one kind of view model draw its separators. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `itemClicked` | signal of IElement | The items of the item's menu as each is chosen, after the item's own Clicked. With itemViews a layout gets the view model the chosen item shows, so one command can answer a menu of documents or recent files. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `shortcut` | text | The keys shown against the row's end, such as "Ctrl+S"; empty to write them from ShortcutKey the platform's way. |
| `shortcutKey` | `other`, `left`, `right`, `up`, `down`, `pageUp`, `pageDown`, `home`, `end`, `enter`, `escape`, `delete`, `back`, `tab`, `space`, `f2`, `plus`, `minus`, `a`, `c`, `f`, `o`, `s`, `w`, `v`, `b`, `e`, `g`, `i`, `n`, `p`, `t`, `y`, `z`, `comma`, `period`, `digit0`, `digit1`, `digit2`, `digit4`, `f3`, `f4`, `f6`, `f7`, `f9`, `f10`, `menu`, `h`, `m`, `f5`, `f11`, `d`, `x`, `j`, `k`, `l`, `q`, `r`, `u`, `digit3`, `digit5`, `digit6`, `digit7`, `digit8`, `digit9`, `f1`, `f8`, `f12`, `insert` | The key that chooses the item from anywhere in the window, with ShortcutModifiers; Other for none. |
| `shortcutModifiers` | `none`, `shift`, `control`, `alt`, `meta` | The modifiers held with ShortcutKey. Control is Command on macOS. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `text` | text | The label. An underscore before a character makes it the access key, shown underlined: in an open menu the key chooses the item, and with Alt it opens a menu bar's title. Two underscores write one. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Meter

A level within a range, such as storage used or reading time left, as a thick bar that is green, then amber from Warning, then red from Critical. Unlike a progress bar it measures a quantity, not work.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `critical` | number | The level from which the meter shows red, or NaN for never. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The most the level reaches. |
| `text` | text | What the meter measures, for screen readers, such as "Storage used". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | The level, kept between 0 and the most. |
| `warning` | number | The level from which the meter shows amber, or NaN for never. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## NavigationView

Pages chosen from a list down the side, as a settings window or an app's main sections are: the list names each page by its Header, and the page chosen fills the room beside it. The list takes the keyboard and is read to screen readers as a list; the pages not chosen are neither drawn nor reached.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isPaneOpen` | true or false | Whether the list of pages shows; off gives the page the whole room. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number | The page shown, from 0 and kept within the pages; one set before the pages are added is kept within them once they are laid out. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The pages the user chooses. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## NumberBox

A number typed or stepped: a field with arrows at its end. The arrow keys, the page keys and the arrows step it; typed text that reads as a number in range sets it as it is typed, and Enter tidies the text.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `columns` | whole number | The width of the box in digits. |
| `decimals` | whole number | The digits after the decimal point the value shows with. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The most value. |
| `minimum` | number | The least value. |
| `step` | number | The step of the arrows and arrow keys, and the step a value snaps to; 0 or less for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | The value, kept within the range. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The changes the user makes, with the new value. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Pager

Moves through numbered pages of results: a previous arrow, the first and last page, the pages around the current one with gaps marked between, and a next arrow.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `page` | whole number | The current page, from 1 to PageCount. Setting it from code signals nothing. |
| `pageChanged` | signal of int | The pages the user goes to. |
| `pageCount` | whole number | The number of pages, at least 1. |
| `text` | text | What is paged, for screen readers, such as "Search results". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Popover

A small raised panel of controls opened under the element it belongs to, such as a zoom field under a toolbar button, with ShowPopover. It takes the keyboard while open; a press outside it or Escape closes it, and the keyboard goes back where it was. It is not placed in a layout's tree itself.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `closed` | signal of RxVoid | The times the popover closes, by the user or from code. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `overAnchor` | true or false | Whether the popover opens directly over its anchor rather than below or above it. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ProgressBar

How far some work has gone.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isIndeterminate` | true or false | Whether how far the work has gone is not known, so a segment slides along the bar instead, or rests in its middle with motion reduced. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | How far the work has gone, from 0 to 1. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ProgressRing

How far work has gone, as a ring of dots that fill clockwise, for a small space such as beside a file's name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | What the work is, for screen readers, such as "Saving". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | How far the work has gone, from 0 to 1. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## PropertyGrid

Lists properties under their category headings with an editor beside each name, as a settings sheet or a property grid does: a text field, a number box, a switch or a combo box by the property's PropertyKind. Its children are made from Properties; each editor keeps its own keyboard and is read with the property's name. Edits come out as Edited; the grid does not change Properties itself.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `edited` | signal of PropertyEdit | The edits the user makes, with the property's name and new value. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `properties` | binding to IReadOnlyList<PropertyItem> | The properties shown; setting a new list makes the editors again. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## RadioButton

One of a set of options of which one is chosen: the radio buttons of the same panel and group name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `checkedChanged` | signal of bool | The changes the user makes, with the new value; an option the user's choice turns off signals false. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `groupName` | text | The name of the set the option belongs to among the radio buttons of its panel; empty is a set too. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isChecked` | true or false | Whether the option is chosen. Setting it from code signals nothing. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## RadioGroup

A column of radio buttons that is one choice: its SelectedIndex is the chosen button's place, so a layout binds the whole set to one number rather than each button to its own flag.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number | The place of the chosen radio button among the group's radio buttons, or -1. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The choices the user makes. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## RangeSlider

A span chosen along a groove with two handles, as for a page range or a price filter: the lower handle never passes the upper. The keyboard moves one handle at a time; Tab goes from the lower handle to the upper before it leaves the control, and Shift+Tab back.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isUpperActive` | true or false | Whether the keyboard moves the upper handle rather than the lower. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `lower` | number | The lower end, kept between the least value and the upper end. Setting it from code signals nothing. |
| `lowerChanged` | signal of double | The changes the user makes to the lower end. |
| `maximum` | number | The most value; both ends are kept within the new range. |
| `minimum` | number | The least value; both ends are kept within the new range. |
| `showTicks` | true or false | Whether a tick marks each step, when there are few enough to read. |
| `step` | number | The step the arrow keys move by, and that the ends snap to; 0 or less for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `upper` | number | The upper end, kept between the lower end and the most value. Setting it from code signals nothing. |
| `upperChanged` | signal of double | The changes the user makes to the upper end. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Rating

A score out of a few stars, such as a review. A click or the arrow keys choose the stars; choosing the current score again clears it, so a score can go back to none.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isReadOnly` | true or false | Whether the score is only shown, so the user cannot change it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | whole number | The number of stars, from 1 to 10. |
| `text` | text | What is rated, for screen readers, such as "Your rating". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | whole number | The score, kept from 0 to Maximum. Setting it from code signals nothing. |
| `valueChanged` | signal of int | The scores the user chooses. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## RichLabel

A paragraph that wraps to its width, with **strong** text, `code` in the fixed-width face and [links](target); a backslash shows the next character as it is. A click, or Enter or Space on the link the keyboard is on, signals the link's target through LinkActivated. Tab visits each link before it leaves the paragraph.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `linkActivated` | signal of string | The targets of the links the user opens. |
| `text` | text | The marked text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Row

A panel that lays its children out start to end.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ScrollBar

A scroll bar on its own, for content the app moves itself, such as a long list drawn in a canvas. Value is where the view starts and ViewportSize how much it shows, in the same units as Maximum.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVertical` | true or false | Whether the bar runs down rather than across. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The size of the whole, at least 0. |
| `step` | number | How far an arrow key moves the view. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | Where the view starts, kept from 0 to Maximum less ViewportSize. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The moves the user makes, with where the view now starts. |
| `viewportSize` | number | How much of the whole the view shows, at least 0. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ScrollView

A column of controls taller than the room it is given, scrolled with the wheel, the scroll bar or by moving the keyboard to a control out of view. Give it a height, or a grow share in a column, so it has less room than its content.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## SegmentedControl

A choice of one from a few, shown as a row of joined buttons, the chosen one filled.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The segments' text. |
| `selectedIndex` | whole number | The chosen segment. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The choices the user makes. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Separator

A thin line that parts groups of controls, across a column or down a row.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## SheetView

A scrolling, zooming view of an app's sheets, such as the pages of a document. The view lays the sheets out, scrolls them by the wheel, the keys, the scroll bars and a drag, zooms them by Control with the wheel or the keys around the point held still, and asks the shared SheetRenderer for the tiles in view and around it, showing a preview and then the last sharp scale until they arrive. The app only renders sheet regions through its ISheetSource, and draws over sheets through an ISheetOverlay.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `arrangement` | `column`, `spread`, `coveredSpread`, `row` | How the sheets are set out. |
| `contextRequested` | signal of SheetPoint | The points a context menu is asked for, by a right click or from the keyboard at the middle of the view, signalled before the menu opens so a view model can fill the menu for what is under the point. A point beside the sheets is on no sheet. |
| `currentSheet` | whole number | The sheet in the middle of the view. Setting it from code scrolls to the sheet and signals nothing. |
| `currentSheetChanged` | signal of int | The sheets the user scrolls to. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fit` | `none`, `width`, `page` | What the zoom follows as the view changes size. Zooming by hand lets go of a fit. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `label` | text | What screen readers call the view, such as the document's title. |
| `marks` | binding to SheetMark[] | The areas drawn over the sheets, such as the matches of a search, in any order. |
| `overlay` | binding to ISheetOverlay | What the app draws over the sheets and how it takes the pointer on them, or null. |
| `pointerMode` | `pan`, `choose` | What a drag with the main button does: move the sheets, or choose a span over them. |
| `renderer` | binding to SheetRenderer | The renderer whose threads and cache the view's tiles come from. The app owns it and disposes it after the view. |
| `sheetClicked` | signal of SheetPoint | The points on sheets the user clicks without dragging, in sheet units from the sheet's top left corner. |
| `shownArea` | binding to SheetArea | An area the view zooms and scrolls to fill itself with, as a zoom to area tool asks; the view lets go of a fit and signals the zoom as the user's. An area on no sheet or with no room does nothing. |
| `source` | binding to ISheetSource | The sheets shown, or null for none. A new source starts at its first sheet. |
| `spanChosen` | signal of SheetSpan | The spans the user drags while PointerMode chooses: one as the pointer moves, then a finished one when the button is let go. A press and release in one place is a click instead. |
| `tone` | binding to SheetTone | The paper and ink the sheets are rendered in. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |
| `zoom` | number | The zoom, where 1 shows sheet units at 96 to the inch, between a tenth and sixteen times. Setting it from code holds the middle of the view and signals nothing. |
| `zoomChanged` | signal of double | The zooms the user makes. |

## ShortcutField

A field that records a keyboard shortcut, as a settings page for key bindings has. With the keyboard on it, the next key and the modifiers held with it become the shortcut, even one a menu uses; Backspace or Delete alone clears it, and Tab, Escape and Enter keep their usual meaning. It shows the shortcut as the platform writes shortcuts.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `placeholder` | text | The hint shown while there is no shortcut, such as "Press a shortcut". |
| `shortcut` | binding to KeyChord | The shortcut. Setting it from code signals nothing. |
| `shortcutChanged` | signal of KeyChord | The shortcuts the user records, including an empty one when they clear it. |
| `text` | text | What the shortcut does, for screen readers, such as "Save shortcut". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Skeleton

Still grey shapes where content will be while it loads: lines of text, a block or a circle. It does not shimmer or pulse, so it draws no attention, and a screen reader hears that the content is loading.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `lines` | whole number | The lines of a text skeleton, from 1 to 20. |
| `shape` | `text`, `block`, `circle` | The shape of the content it stands in for. |
| `text` | text | What is loading, for screen readers, such as "Loading comments". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Slider

A level chosen along a groove, between a least and a most value, in steps.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVertical` | true or false | Whether the slider runs up, with the least at the bottom, rather than across. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The most value; the value is kept within the new range. |
| `minimum` | number | The least value; the value is kept within the new range. |
| `showTicks` | true or false | Whether a tick marks each step, when there are few enough to read. |
| `step` | number | The step the arrow keys move by, and that the value snaps to; 0 or less for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | The value, kept between the least and the most. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The changes the user makes, with the new value. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Spacer

Empty room that takes a share of a panel's spare space, to push what follows it to the far end.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## SplitView

Two panes, its first two shown children, with a divider between them the user drags or moves with the arrow keys. The panes sit side by side, or one above the other when IsStacked is set.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The two panes, the first before the divider.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isStacked` | true or false | Whether the panes sit one above the other rather than side by side. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `position` | number | Where the divider is, as the share of the room the first pane takes, from 0 to 1. Setting it from code signals nothing. |
| `positionChanged` | signal of double | The moves the user makes, with the new position. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## StatusBar

A row of short facts along the foot of a window, such as the page shown or the zoom, on the header colours.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## StepIndicator

Shows where the user is in a task of several steps, as a wizard's step list does: each step numbered with its name under it, the steps done ticked, and a line joining them. The user can go back to a step done; with IsLinear off, to any step.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `current` | whole number | The step the user is on, from 0; the number of steps once every step is done. Setting it from code signals nothing. |
| `currentChanged` | signal of int | The steps the user goes to. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLinear` | true or false | Whether the user can go back only to steps done; off lets them go to any step. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `steps` | list of text | The names of the steps, in order; at most twenty are shown. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Switch

An on or off setting that applies at once, drawn as a sliding switch with its label after it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isOn` | true or false | Whether the setting is on. Setting it from code signals nothing. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `text` | text | The label. |
| `toggled` | signal of bool | The changes the user makes, with the new value. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TabPage

One page of a TabView: a column of controls under a tab with its header.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `header` | text | The text of the page's tab. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isClosable` | true or false | Whether the page's tab has a close button, which asks the tab view to close it. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TabView

Pages of controls of which one shows at a time, chosen from a strip of tabs. Add TabPage children; other children are ignored. Every page is measured, so the view keeps one size whichever page is open, but only the open page is laid out and drawn.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The tab view's pages, each a TabPage.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `canReorderTabs` | true or false | Whether dragging a tab requests a reorder without selecting it. |
| `closeRequested` | signal of TabPage | The pages the user asks to close, by their close button, middle click or Delete on the strip. The app removes the page, or keeps it. |
| `contextRequested` | signal of TabContextRequest | Context requests on tab headers, such as right clicks. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `reorderRequested` | signal of TabReorderRequest | The tab moves the user requests, without changing the order until the app accepts. |
| `selectedIndex` | whole number | The open page. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The pages the user opens, by their place. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `tabStripTrailingSpace` | number | The space reserved at the end of the tab strip, in device pixels. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Table

Rows of text under column headings. Columns are as wide as their text needs, sampled from the first rows, and the last takes the room left. Clicking a heading asks for that order through Sorted; the app sorts its rows and gives them back, so the table never holds a second copy of the data.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `activated` | signal of int | The rows the user opens with Enter. |
| `columns` | list of text | The column headings. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `rows` | rows of text | The rows, each a list of its cells' text in column order. |
| `selectedIndex` | whole number | The current row, or -1. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The rows the user makes current. |
| `sortColumn` | whole number | The column the rows are ordered by, shown with an arrow on its heading, or -1. |
| `sortDescending` | true or false | Whether the order runs from the largest down. |
| `sorted` | signal of TableSort | The orders the user asks for by clicking a heading: the same heading again turns the order round. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## Tag

A short word in a rounded box, such as a label on a file or a filter. A checkable tag turns on and off like a check box, and a removable one shows a cross that removes it; Delete or Backspace removes it from the keyboard.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `checkedChanged` | signal of bool | The changes the user makes to a checkable tag, with the new value. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isCheckable` | true or false | Whether a click turns the tag on and off. |
| `isChecked` | true or false | Whether a checkable tag is on. Setting it from code signals nothing. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isRemovable` | true or false | Whether the tag shows a cross that removes it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `removed` | signal of RxVoid | A signal each time the user removes the tag. The app takes it away; the tag stays until then. |
| `text` | text | The word. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TextField

A one-line text field.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `columns` | whole number | The width of the field in average characters, used when it is measured. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `error` | text | Why the text is not valid, shown under the field in the warning colour with the field outlined, and read to screen readers; empty when it is valid. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isReadOnly` | true or false | Whether the user can select and copy the text but not change it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `text`, `password`, `search`, `multiLine` | What the field holds: plain text, a password, or a search. |
| `mask` | text | The mask the text keeps to, as a masked text box's: 0 a digit and 9 an optional one, L a letter and ? an optional one, A a letter or digit and a an optional one, & any character and C an optional one, \ before a character to write it as it is, and any other character written as it is. Empty places show _. Empty for no mask. |
| `placeholder` | text | The hint shown while the field is empty. |
| `rows` | whole number | The number of lines a multi-line field shows before it scrolls. |
| `suggestions` | list of text | The suggestions offered as the user types: those that hold the text open in a list under the field, as an auto-complete box or an editable combo box does. Empty offers none. |
| `text` | text | The text. Setting it from code signals nothing and puts the caret at the end. |
| `textChanged` | signal of string | The edits the user makes, with the new text. Text set from code is not signalled, so a binding never echoes. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TileView

Tiles in rows that fill the view's width, such as page thumbnails or file icons. Only the rows in view are drawn, and a picture's surface is let go when its tile scrolls out of view, so a thousand tiles hold only the memory of the ones shown. The arrows move across and down, and Enter opens the current tile.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `activated` | signal of int | The tiles the user opens with Enter. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `selectedIndex` | whole number | The current tile, or -1. Setting it from code signals nothing. |
| `selectionChanged` | signal of int | The tiles the user makes current. |
| `tileSize` | whole number | The side of the square each picture is fitted into, in device pixels. |
| `tiles` | binding to IReadOnlyList<Tile> | The tiles. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TimePicker

A time of day as hours and minutes, in the culture's 12 or 24 hour form, with a stepper. Up and Down change the part the keyboard is on, minutes by MinuteStep; Left and Right move between the parts; digits type into the part.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `minuteStep` | whole number | The minutes Up and Down move. |
| `time` | time, such as 14:30 | The time, or null for none. Setting it from code signals nothing. |
| `timeChanged` | signal of TimeOnly | The times the user sets. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## ToolBar

A row of tool buttons and other controls across a window, on the header colours.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |
| `wrap` | true or false | Whether commands flow to another row when the bar is too narrow. |

## ToolButton

A flat button of a tool bar, with a glyph, a label or both; it can stay pressed as an option that is on or off.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleName` | text | The name spoken by screen readers, or empty to use the text or tool tip. |
| `checkedChanged` | signal of bool | The changes the user makes to a toggle. |
| `clicked` | signal of RxVoid | The presses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph, or None. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `icon` | binding to IToolIcon | The app-owned icon, which takes precedence over the built-in glyph. |
| `isChecked` | true or false | Whether a toggle is on. Setting it from code signals nothing. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isToggle` | true or false | Whether the button stays pressed while on, as an option. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `showText` | true or false | Whether to draw the text beside the icon without changing the accessible name. |
| `text` | text | The label; empty for a glyph alone, which then needs a tool tip. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## TreeView

Nested items that open and close, such as folders or chapters. The arrows move through the shown items, Right opens one or steps into it, Left closes one or steps out to its parent, and Enter opens the item as the app sees fit.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemTree`: the tree shows a row for each item of a view model tree, its text and the items under it read through the members named, with the selected item kept in step.

| Member | Takes | Description |
| --- | --- | --- |
| `activated` | signal of TreeNode | The items the user opens with Enter. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `roots` | tree items | The items at the top of the tree. |
| `selectedNode` | binding to TreeNode | The current item, or null. Setting it from code signals nothing. |
| `selectionChanged` | signal of TreeNode | The items the user makes current. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |

## WrapPanel

A panel that places its children left to right and starts a new row when the next child does not fit, like a line of words. Each child keeps the size it asks for. Use it for chips, tags, buttons or thumbnails whose number changes.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number | The height asked for in device pixels, or NaN to take the measured height. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `padding` | number | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number | The space between children in device pixels, or NaN for the look's spacing. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number | The width asked for in device pixels, or NaN to take the measured width. |
