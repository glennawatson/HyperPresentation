# Layout elements

Every element a `*.ui.json` layout can name, with the members it can set, bind or wire. A test writes this page from the element types, so it always matches them; see [layouts](layouts.md) for how values, bindings and signals are written.

## Accordion

A column of Expander sections of which only one is open at a time: opening one closes the one that was open, so the column stays short.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Avatar

A person or account shown as a circle: their picture, or without one the initials of their name on a colour picked from the name, so the same name always has the same colour.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `image` | ImagePixels as an object of its members, or as text where it reads itself from text | The person's picture, or null to show their initials. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The person's name, which gives the initials and the name a screen reader speaks. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Badge

A small rounded mark with a count or a word, such as "3" unread or "New", in the colour of its kind.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `information`, `success`, `warning`, `error` | The kind, which gives the colour: the accent for information. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The count or word. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## BlockList

A long run of text blocks, such as paragraphs and headings, shown for reading. Blocks have different heights and come from an IBlockSource a group at a time as they near the screen, so a very long text is never loaded whole. The text is set by its typography: face, size, line and paragraph spacing, line width and colours. One block is current: a click or the arrow keys move it, Enter or a double click chooses it, and the others can fade. Highlights mark runs of characters, such as search matches. It scrolls like any list and reads to screen readers as a list of headings and items. It fills its place like a list does, so give it a grow share or a height; it holds only its own view, so add nothing to it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `chosen` | signal of int | The blocks the user chooses with Enter or a double click. |
| `current` | whole number; at least -1 | The current block, or -1 for none. Setting it from code scrolls it into view and signals nothing. |
| `currentChanged` | signal of int | The blocks the user makes current. |
| `dimming` | number; at least 0, at most 1 | How far the blocks other than the current one fade, from 0 for not at all to 1 for the paper's colour. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `firstVisible` | whole number | The block at the top of the view. Setting it from code scrolls it to the top and signals nothing. |
| `firstVisibleChanged` | signal of int | The first visible block each time the user scrolls it into a new place. |
| `fontFamily` | `sans`, `serif`, `mono` | The kind of face the text is set in. |
| `fontSize` | number; at least 0 | The text size, in the unit of the window's body text; 0 uses the window's own size. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `highlightColor` | colour | The colour behind Highlights as 0xAARRGGBB, or 0 for the theme's. |
| `highlights` | list of TextHighlight as an object of its members, or as text where it reads itself from text | The runs of characters drawn with a highlight behind them, such as search matches. A run that covers nothing is ignored. |
| `ink` | colour | The text colour as 0xAARRGGBB, or 0 for the window's own. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `label` | text | What screen readers call the list, such as the open text's title. |
| `lineSpacing` | number; at least 1 | The distance from one line to the next as a multiple of the text's own line height; below 1 is taken as 1. |
| `maxLineChars` | whole number; at least 0 | The most characters a line may hold, which keeps lines easy to follow on a wide window; 0 for the whole width. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `paper` | colour | The background colour as 0xAARRGGBB, or 0 for the window's own. |
| `paragraphSpacing` | number; at least 0 | The space after each block as a multiple of the line height; below 0 is taken as 0. |
| `sentenceHighlight` | TextHighlight as an object of its members, or as text where it reads itself from text | The sentence being read, drawn lightly under the highlights and the word, or null. |
| `sentenceHighlightColor` | colour | The colour behind SentenceHighlight as 0xAARRGGBB, or 0 for the theme's. |
| `source` | binding to IBlockSource | Where the blocks come from; changing it starts the list again from its top. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
| `wordHighlight` | TextHighlight as an object of its members, or as text where it reads itself from text | The word being read, drawn strongly over the sentence, or null. |
| `wordHighlightColor` | colour | The colour behind WordHighlight as 0xAARRGGBB, or 0 for the theme's. |

## Breadcrumb

The trail of places above the one the user is in, outermost first, such as folders or chapters: each earlier place is a link back, a chevron parts them, and the place the user is in ends the trail in strong text. Left and Right move between the places, Enter goes to one.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `activated` | signal of int | The places the user goes back to, by their place in Items. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The places, outermost first; the last is where the user is. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## BusyIndicator

Shows that work is under way with no known end: a ring of dots that turns while the window draws frames for it, or holds still when the look asks for reduced motion.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isActive` | true or false | Whether work is under way; an idle indicator draws nothing and asks for no frames. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the work is, for screen readers, such as "Loading pages". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Button

A push button.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `clicked` | signal of RxVoid | The presses, by pointer, Space or Enter. |
| `dialogAction` | `none`, `accept`, `cancel` | What a click does to the dialog the button is in, after the click is signalled. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph shown before the label, or alone for an icon button such as close or help; None for none. A glyph alone needs a tool tip, which readers speak. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `iconName` | text | The name of an icon in the window's icon sets, such as one an icons member of the layout declares, shown in place of Glyph, which shows when no set has the icon. An icon alone needs a tool tip, which readers speak. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isDefault` | true or false | Whether Enter presses this button wherever the keyboard is in the window. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## CalendarView

A month of days to choose a date from, its weeks starting on the culture's first day. The arrows move a day or a week, Page Up and Page Down a month, and Enter or Space chooses; the buttons either side of the month's name turn the page. With IsRange on, a choice starts a run and the next ends it, and Shift with a movement key previews the run.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `blockedDates` | list of ISO date | The days the user cannot choose; they are drawn faint. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isRange` | true or false | Whether the user chooses a run of days: the first choice is its start and the next its end, earlier or later. SelectedDate is the start and RangeEnd the end. Turning it off clears the end. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `markedDates` | list of ISO date | The days drawn bold with a dot under them. |
| `month` | ISO date | The month shown; any day in it will do. The first and last months there are show their neighbours, so the six-week grid fits. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `rangeChanged` | signal of DateSpan | Each run of days the user finishes choosing, earlier day first. |
| `rangeEnd` | ISO date | The last day of the chosen run, or null while the run has no end. Used only when IsRange is on. |
| `selectedDate` | ISO date | The chosen date, or null. Setting it from code signals nothing. |
| `selectedDateChanged` | signal of DateOnly | The dates the user chooses. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Canvas

A box an app draws in itself, such as a document viewer's pages, placed in a layout like any element. The app's ICanvasContent draws straight into the frame and is offered the canvas's input first: a press it takes holds the pointer until release, for drags. The canvas takes the keyboard in Tab order and shows the focus ring around itself.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleContent` | binding to IAccessibleTree | The app-owned accessible tree mounted below this canvas, or null to detach it. |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `content` | binding to ICanvasContent | What the canvas shows, or null for nothing. |
| `cursor` | `inherit`, `arrow`, `hand`, `cross`, `text`, `move`, `resizeAcross`, `resizeDown` | The pointer's shape over the canvas, which the content changes as it moves, such as a text beam over text. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isFocusable` | true or false | Whether the canvas takes the keyboard in Tab order. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `label` | text | What screen readers call the canvas, such as the open document's title. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `role` | `unknown`, `application`, `window`, `dialog`, `panel`, `group`, `button`, `checkBox`, `radioButton`, `toggleButton`, `edit`, `label`, `list`, `listItem`, `menu`, `menuBar`, `menuItem`, `scrollBar`, `slider`, `spinButton`, `tabList`, `tabItem`, `tree`, `treeItem`, `table`, `tableRow`, `tableCell`, `columnHeader`, `heading`, `paragraph`, `document`, `image`, `link`, `separator`, `toolBar`, `statusBar`, `progressBar`, `comboBox`, `landmark`, `toolTip`, `scrollPane`, `section`, `splitPane`, `calendar` | What screen readers take the canvas to be. |
| `scrollChanged` | signal of CanvasScrollState | Changes to the extent, viewport or clamped offset, reported on the UI thread. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Card

A raised box that holds one thing's details together, such as a recent document's name and date, on the view's own background.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Carousel

Shows one of its children at a time, as a flip view or a slide show does, with a strip under it: arrows to the previous and next child and a dot for each, or the position as numbers when there are more than twenty. Left and Right move through the children; it never moves on its own.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLooping` | true or false | Whether moving on from the last child goes to the first, and back from the first to the last. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number; at least -1 | The child shown, from 0 and kept within the children there are. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The children the user moves to. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Chart

A chart of one or more series as lines, areas or bars, with grid lines, value labels and a title. The picture is drawn once for the data and size and shown every frame after, and a long series is cut to the pixels it has, so a chart of a million values costs no more to show than one of a few hundred. The pointer lights a value and shows it; the keyboard moves between values with the arrow keys (Left and Right along the chart, Up and Down between series) and Home and End. Screen readers get a summary of the data and the value the keyboard is on.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `areaText` | text | What screen readers hear for an area chart in its summary. |
| `barText` | text | What screen readers hear for a bar chart in its summary. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `edge` | number | The room a line keeps at either end of the plot for its width, as last drawn. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `hoverPoint` | ChartPoint as an object of its members, or as text where it reads itself from text | The value under the pointer, or None. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `line`, `area`, `bar` | How the series are drawn. |
| `labels` | list of text | The text along the bottom, one for each place along the chart; a long list shows only as many as fit. |
| `lineText` | text | What screen readers hear for a line chart in its summary. |
| `maximum` | number | The value at the top of the chart, or NaN to follow the data. |
| `minimum` | number | The value at the bottom of the chart, or NaN to follow the data. |
| `noValueText` | text | What the read-out of a place with no value says. |
| `noValuesText` | text | What the summary says of a series with no values. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `plot` | LayoutRect as an object of its members, or as text where it reads itself from text | Where the plot was last drawn, in the window's device pixels. |
| `pointChosen` | signal of ChartPoint | The values the user chooses, with a press or the keyboard. |
| `series` | list of ChartSeries as an object of its members, or as text where it reads itself from text | The series, each a name and its values. The chart reads the values where they are: after changing them in place, call Refresh or set a new list. |
| `seriesText` | text | The word after the number of series in the summary, such as "series". |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `title` | text | The title, shown above the chart and spoken first by screen readers. |
| `toText` | text | The word between the least and the most value of a series in the summary, such as "to". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `valuesText` | text | The word after the number of values in the summary, such as "values". |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## CheckBox

An option that is on or off.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isChecked` | true or false | Whether the option is on. Setting it from code signals nothing. |
| `isCheckedChanged` | signal of bool | The changes the user makes, with the new value. Changes made from code are not signalled, so a binding never echoes. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isIndeterminate` | true or false | Whether the box shows a mixed state, as one that sums up several options does when only some are on. Only code sets it; the user's next click turns it on. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ColorEditor

Chooses any colour, apart from the swatches of a ColorPicker: an area that is a square or a colour wheel (see Area), a bar, a bar for the alpha when ShowAlpha is set, a swatch showing the colour, and a field for its hex code. The Model picks what they move: in HSV (also called HSB) a square sets saturation across and brightness down and the bar sets the hue; in HSL it is lightness; a wheel puts the hue round it and the saturation out from its middle, and the bar sets the brightness or lightness; in RGB the area sets red and green and the bar sets blue. The element makes these children itself and lays them out, so do not add children. Arrow keys move the handle of the square or bar that has the keyboard, one step at a time and ten with Shift. A drag changes Color as it goes; the hex code and the spoken values follow when the drag ends or a key is used.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `area` | `square`, `wheel` | The shape of the main area: a square, or a colour wheel. A wheel needs a hue, so the RGB model shows a square. |
| `color` | colour | The colour as ARGB. Setting it from code signals nothing. |
| `colorChanged` | signal of uint | The colours the user chooses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `model` | `hsv`, `hsl`, `rgb` | How the colour is split into what the area and bar move: HSV (HSB), HSL or RGB. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `showAlpha` | true or false | Whether the editor shows a bar for the alpha. Without it every colour the user chooses is solid. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ColorPicker

A set of named colour swatches to choose one from, as a radio set: a click or the arrow keys choose at once. The default set is twelve muted colours that sit well together; an app gives its own with Colors and ColorNames.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `allowCustom` | true or false | Whether a last swatch, marked with a plus, opens a ColorEditor to choose any colour. A colour chosen there that is not in Colors shows on that swatch. Enter or Space opens it too. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `colorNames` | list of text | The colours' names, which screen readers speak, in the same order. |
| `colors` | list of colour | The colours offered, as ARGB. |
| `columns` | whole number; at least 1 | The number of swatches in a row. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `selectedColor` | colour | The chosen colour, as ARGB; zero for none. Setting it from code signals nothing. |
| `selectedColorChanged` | signal of uint | The colours the user chooses. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Column

A panel that lays its children out top to bottom.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ComboBox

A choice of one item from a list that opens below the box.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the box offers each item of a view model collection, its text read through the member named, following the collection's changes, with the chosen item kept in step.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many items there are, each time the person nears the end of them, so that more can be added before they get there. It tells once until there are more items or the person moves away. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The items. |
| `loadAheadRows` | whole number; at least 0 | How many rows before the end EndNeared tells; 0 for as many as are in view. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `selectedIndex` | whole number; at least -1 | The chosen item, or -1 for none. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The choices the user makes, with the chosen item. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## DatePicker

A date shown in the culture's short form, which opens a calendar under itself on a click, Space, Enter or Alt+Down. Choosing a day closes the calendar; Escape or a click elsewhere closes it unchanged.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `blockedDates` | list of ISO date | The days the user cannot choose. |
| `date` | ISO date | The date, or null for none. Setting it from code signals nothing. |
| `dateChanged` | signal of DateOnly | The dates the user chooses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endDate` | ISO date | The last day of the run, or null for none. Used only when IsRange is on. Setting it from code signals nothing. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isRange` | true or false | Whether the picker takes a run of days: Date is its start and EndDate its end, shown as "start to end". |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `markedDates` | list of ISO date | The days the calendar draws bold with a dot under them. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `placeholder` | text | The text shown when there is no date. |
| `rangeChanged` | signal of DateSpan | Each run of days the user chooses, earlier day first. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Dialog

A modal dialog: a framed column of controls under a heading, shown over the window with ShowDialog. While it is open the window behind is dimmed and takes no input, the keyboard moves only among the dialog's controls, Enter presses its default button and Escape closes it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `closed` | signal of RxVoid | The signal that the dialog closed, by Escape, a button that closes it, or code. |
| `dialogResult` | true or false | The dialog's answer. Setting true accepts and closes a shown dialog, false closes it without accepting, and null leaves it open. A layout binds a view model's answer here, so the view model decides when its dialog is done, such as after checking a password. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `title` | text | The heading. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## DialogButtons

A dialog's buttons, at the right of their row and all as wide as the widest. The default button goes where the platform puts it: first on Windows and KDE, last on macOS and GNOME, so an app lists its buttons once and each platform reads them as its own.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `order` | `affirmativeFirst`, `affirmativeLast` | Where the default button goes; unset, where the window's platform puts it. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## DockPanel

A panel that docks its children to its edges in order, as a window docks its toolbar, status bar and side panes: each child with a Dock side takes its own height or width along that edge of the room left, and the children with no side share what remains from top to bottom.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## EmptyState

What a view shows when it has nothing yet, such as no documents open: a large glyph, a title and a line of help, centred in the space, so the empty space reads as calm and intended rather than broken.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph over the title, or None. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `iconName` | text | The name of an icon in the window's icon sets shown over the title in place of Glyph, which shows when no set has the icon. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `message` | text | The line of help under the title, such as "Drop a file here or press Ctrl+O". |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `title` | text | The title, such as "No documents open". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Expander

A heading that shows or hides the controls under it, as a disclosure group does on macOS and an expander does on Windows and KDE.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `header` | text | The heading the user clicks. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isExpanded` | true or false | Whether the controls under the heading show. Setting it from code signals nothing. |
| `isExpandedChanged` | signal of bool | The changes the user makes, with the new value. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Grid

Children in rows of a fixed number of columns, filled across then down, as a settings form lays out labels and fields. Each column is as wide as its widest child and the last column takes the room left, so fields line up without any sizing.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `columns` | whole number; at least 1, at most 16 | The number of columns, from one to sixteen. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isUniform` | true or false | Whether every cell is the same size, as a uniform grid of tiles or buttons: each column as wide as the widest child and each row as tall as the tallest, sharing any room left evenly. Otherwise each column fits its widest child, each row its tallest, and the last column takes the room left, as a form of labels and fields does. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Group

A framed group of controls under a heading, laid out top to bottom, as a KDE group box.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `title` | text | The heading over the frame; empty for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Icon

A glyph on its own, such as beside a heading, at the size of the interface text's icons or twice that.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `description` | text | What the icon means, for screen readers; an icon without one is passed over as decoration. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `iconName` | text | The name of an icon in the window's icon sets shown in place of Glyph, which shows when no set has the icon. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLarge` | true or false | Whether the icon is twice the usual size. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ImageView

A picture, fitted inside its box without stretching and never drawn larger than its pixels, so it stays sharp. Its pixels go to the render backend once, and again only when the picture or the backend changes.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `description` | text | What the picture shows, which screen readers speak; empty marks a picture as decoration. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `frameVersion` | whole number | A number that changes with each new picture of Frames, which makes the view copy it. |
| `frames` | binding to IFrameSource | A picture that changes, such as video an app decodes itself, shown in place of Image; the view copies its latest picture now and each time FrameVersion changes. null shows none. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `image` | ImagePixels as an object of its members, or as text where it reads itself from text | The picture, or null for none. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## InfoBar

A notice across a window or form, such as "The file was saved" or "No connection", tinted by its kind with a stripe along its start, and with a close button when the user may dismiss it. Its children, usually buttons such as "Reload", stand at its end. Across a whole window it is a flat band under the bars; inside a form it is a framed box.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `closed` | signal of RxVoid | The signal that the user closed the notice; it hides itself as it closes. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isClosable` | true or false | Whether the notice has a close button. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `information`, `success`, `warning`, `error` | The kind of notice. |
| `message` | text | The message. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `title` | text | The heading, in strong text; empty for none. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## InkPad

A box the user draws in with a mouse, pen or finger, such as a pad for a handwritten signature. Each stroke from a press to its release is kept and signalled. The strokes are only drawn, never read, so a layout should offer another way to give the same answer, such as typing a name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `inkWidth` | number; at least 1, at most 32 | The width of the ink in device pixels, from 1 to 32. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `strokeDrawn` | signal of InkStroke | The strokes the user finishes, each as it is let go. |
| `strokes` | list of InkStroke as an object of its members, or as text where it reads itself from text | The strokes shown, oldest first. Setting them from code signals nothing, so a binding never echoes. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the pad is for, for screen readers, such as "Draw your signature". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ItemSpinner

One choice from a short ordered list, stepped through with up and down arrows, such as a size or a day of the week. It takes the room of a number box and suits a list whose order matters more than seeing every choice at once.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `columns` | whole number; at least 1 | How many characters wide the spinner is. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `isWrapping` | true or false | Whether stepping past either end goes round to the other. |
| `items` | list of text | The choices, in order. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `selectedIndex` | whole number; at least -1 | The chosen item, or -1 for none. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The choices the user makes. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label read to screen readers. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## KeyBindingEditor

Lets a person see and change the keys of every action in a KeyBindingRegistry. It is built from ordinary controls, so it follows the window's palette, high contrast theme and text size, and every part has a screen reader name and works from the keyboard. Actions are grouped under collapsible category headings the host chose, and each shows its keys, its default and what it does. A person can search by name or by pressing the keys they remember, choose Change and press new keys (Escape cancels, Backspace removes the key), reset one action or all of them, and undo the last change. When keys belong to another action the editor says so in words and offers one button to take them. Nothing changes without a press, and nothing disappears on a timer.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `registry` | binding to KeyBindingRegistry | The registry whose actions the editor shows and changes, or null to show nothing. Setting it builds the editor's controls, and the editor then follows the registry's changes, including ones made on another thread. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Label

Plain text.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `body`, `heading`, `hint`, `title`, `error` | The kind of text: body, heading or hint. |
| `maxLineChars` | whole number; at least 0 | The most characters a line of a label that wraps may hold, which keeps lines easy to follow in a wide window; 0 for the whole width. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
| `widthTemplate` | text | The longest text the label will show, to keep its width from changing as the text does, such as the widest time of a clock. The label is as wide as this text with every digit as wide as the widest digit of the font, or as its own text when that is wider. |
| `wraps` | true or false | Whether the text breaks onto more lines to fit the width, and at its own line ends. The text is shown as it is, so a name or a message from outside the app is safe in it; use a RichLabel for text with marks. |

## Link

Text that acts when chosen, drawn in the link colour and underlined, as for "Learn more" or a web address.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `clicked` | signal of RxVoid | The times the link is followed, by pointer, Space or Enter. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `target` | text | The address the link stands for, which the app opens; HyperPresentation only passes it on. |
| `text` | text | The text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ListView

A list of text rows of which one can be chosen. Only the rows in view are measured and drawn, so a list of a hundred thousand items costs a frame no more than a list of ten.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the list shows a row for each item of a view model collection, its text read through the member named, following the collection's changes, with the selected item kept in step and a command run with each row opened.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `activated` | signal of int | The rows the user opens with Enter. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `barVisibility` | `auto`, `always`, `hidden` | When the scroll bar shows: when the rows overflow, always, or never. |
| `checkedIndices` | list of whole number | The checked rows, in order. Setting them from code signals nothing. |
| `checkedIndicesChanged` | signal of IReadOnlyList<int> | The checked rows each time the user checks or clears one. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many items there are, each time the person nears the end of them, so that more can be added before they get there. It tells once until there are more items or the person moves away. |
| `followsSelection` | true or false | Whether the list scrolls to show a selection the app sets, as it does unless turned off. A list the user scrolls stays where it is until the selection moves again. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isMultiSelect` | true or false | Whether each row has a check box, so several can be chosen: a click or Space turns the row's check over. The current row is still SelectedIndex. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The items. |
| `loadAheadRows` | whole number; at least 0 | How many rows before the end EndNeared tells; 0 for as many as are in view. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `scrollStep` | number; at least 0 | How far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows. |
| `selectedIndex` | whole number; at least -1 | The chosen row, or -1 for none. Setting it from code signals nothing, and scrolls the list to the row unless FollowsSelection is off. One set before there are items is taken once they arrive. |
| `selectedIndexChanged` | signal of int | The choices the user makes, with the chosen row. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `thumbSize` | number; at least 0 | The shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number; at least 1 | The rows shown when the list is measured. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## MediaBar

The play and seek bar of a video: a play or pause button, a seek bar and the time as "1:23 of 4:56". It decodes and plays nothing itself: the app sets Position, Duration and IsPlaying from its player, and drives the player from IsPlayingChanged and PositionChanged. Its three children are made by the bar. Space plays or pauses; on the seek bar, Left and Right seek by StepSeconds and Home and End go to the ends.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `duration` | TimeSpan as an object of its members, or as text where it reads itself from text | The length of the media; 0 for not known, which leaves the seek bar unused. The position is kept within it. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `hourText` | text | The word for an hour in SpokenTime; an "s" is added for any number but 1. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isPlaying` | true or false | Whether the media is playing, which the button shows as pause. Setting it from code signals nothing. |
| `isPlayingChanged` | signal of bool | The changes of play and pause the user asks for, with whether to play. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `minuteText` | text | The word for a minute in SpokenTime; an "s" is added for any number but 1. |
| `ofText` | text | The word between the two times, as the "of" of "1:23 of 4:56". |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `pauseText` | text | What the button is called while it plays. |
| `playText` | text | What the button is called while it is paused. |
| `position` | TimeSpan as an object of its members, or as text where it reads itself from text | The place in the media, kept between 0 and the duration (any time at or after 0 while the duration is unknown). Setting it from code signals nothing. |
| `positionChanged` | signal of TimeSpan | The seeks the user makes, with the new position. |
| `secondText` | text | The word for a second in SpokenTime; an "s" is added for any number but 1. |
| `seekText` | text | What screen readers call the seek bar. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `stepSeconds` | number | The seconds the arrow keys seek by; a value of 0 or less, or one that is not finite, seeks by 5. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## MediaPlayer

Plays a video or sound file: the picture, the sound and a MediaBar to play, pause and seek. HyperCodecs reads the file on a worker, and the picture reaches the window's render backend once for each frame. The sound plays through the system's output and the picture follows what is heard. Set Source to a path, or call Load. With the window's reduce motion setting on, AutoPlay shows the first picture and waits for the user to press play. Space plays or pauses, Left and Right seek, Home and End go to the ends, Up and Down change the volume, M mutes and F takes the window full screen.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `acceleration` | `auto`, `gpu`, `cpu` | Where the pictures are decoded and shown. Auto follows the system and the window's render backend. A change applies to the next media opened. ActiveAcceleration says what is in use. |
| `accelerationChanged` | signal of Acceleration | The changes of ActiveAcceleration. |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `autoPlay` | true or false | Whether the media plays as soon as it is open. With the window's reduce motion setting on it only shows the first picture. |
| `bufferingText` | text | The word for the state while the player waits for a picture. |
| `description` | text | What screen readers call the video. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `ended` | signal of RxVoid | The times the media plays to its end. |
| `endedText` | text | The word for the state once the media has ended. |
| `failed` | signal of string | The times the media cannot be opened or played, with why. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isPlaying` | true or false | Whether the media plays. Setting it plays or pauses. |
| `isPlayingChanged` | signal of bool | The changes of play and pause the user asks for, with whether to play. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `loop` | true or false | Whether the media starts again when it ends. |
| `muted` | true or false | Whether the sound is silent. The volume is kept. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `pausedText` | text | The word for the state while the media is paused. |
| `playingText` | text | The word for the state while the media plays. |
| `position` | TimeSpan as an object of its members, or as text where it reads itself from text | The place in the media. Setting it goes there; the place is kept between 0 and the duration. |
| `positionChanged` | signal of TimeSpan | The seeks the user makes, with the new position. |
| `source` | text | The path of the media file; empty for none. The file is opened when the player is first drawn, or at once when it already is. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `volume` | number; at least 0, at most 1 | The volume from 0 to 1; a value outside that is kept inside it, and one that is not a number is 1. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Menu

A menu of items and separators shown where it is asked for, such as under the pointer for a right click, with ShowMenu, or as an element's ContextMenu.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `opened` | signal of IElement | The element each time the menu opens as a context menu on it: the element under the pointer or with the keyboard, which may be a child of the element the menu is set on. The signal comes before the menu shows, so items can be changed. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## MenuBar

A row of menu titles across the top of a window, each a MenuItem whose children are its menu. Alt or F10 opens the first menu from the keyboard, and the shortcut keys of its items work from anywhere in the window.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
| `wrap` | true or false | Whether menu titles flow to another row when the bar is too narrow. |

## MenuButton

A button that opens a menu of its children, the menu items and separators, under itself. As a split button it does its own action from its main part and opens the menu from the arrow at its end, as a Save button with Save As under it does.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `clicked` | signal of RxVoid | The presses of a split button's main part. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph before the label, or None. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `iconName` | text | The name of an icon in the window's icon sets shown in place of Glyph, which shows when no set has the icon. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isSplit` | true or false | Whether the button is a split button, with an action of its own beside the menu's arrow. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## MenuItem

One row of a menu, or a title of a MenuBar. Its children, more items and separators, are the menu it opens; an item with none is an action, or an option when it is checkable.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `actionId` | text | The id of the key binding action the item stands for, or empty for none. The item's shortcut is then the action's current chord from the window's key bindings, so a person who changes the keys sees them change here, and the item is chosen by any of the action's chords. ShortcutKey is used when the id names no action. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `clicked` | signal of RxVoid | The times the item is chosen. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph shown before the label when the item is not ticked, or None. |
| `group` | text | The set of choices the item belongs to, or empty for none. Choosing an item of a set ticks it with a dot and clears the others of its menu in the same set, as radio buttons do. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `icon` | binding to IToolIcon | The app-owned icon shown before the label when the item is not ticked, in place of Glyph. |
| `iconName` | text | The name of an icon in the window's icon sets, such as one an icons member of the layout declares, shown before the label when the item is not ticked. The glyph shows when no set has an icon of the name. |
| `isCheckable` | true or false | Whether the item is an option that is on or off, which shows a tick when on. |
| `isChecked` | true or false | Whether a checkable item is on. Setting it from code signals nothing. |
| `isCheckedChanged` | signal of bool | The changes the user makes to a checkable item. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isHeading` | true or false | Whether the item is a heading over the items after it, which is never chosen or reached by the keys. |
| `isSeparator` | true or false | Whether the item is drawn as a line between groups of items, which is never chosen or reached by the keys, as a Win32 separator item is. It lets a menu built from one kind of view model draw its separators. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `itemClicked` | signal of IElement | The items of the item's menu as each is chosen, after the item's own Clicked. With itemViews a layout gets the view model the chosen item shows, so one command can answer a menu of documents or recent files. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `shortcut` | text | The keys shown against the row's end, such as "Ctrl+S"; empty to write them from ShortcutKey the platform's way. |
| `shortcutKey` | `other`, `left`, `right`, `up`, `down`, `pageUp`, `pageDown`, `home`, `end`, `enter`, `escape`, `delete`, `back`, `tab`, `space`, `f2`, `plus`, `minus`, `a`, `c`, `f`, `o`, `s`, `w`, `v`, `b`, `e`, `g`, `i`, `n`, `p`, `t`, `y`, `z`, `comma`, `period`, `digit0`, `digit1`, `digit2`, `digit4`, `f3`, `f4`, `f6`, `f7`, `f9`, `f10`, `menu`, `h`, `m`, `f5`, `f11`, `d`, `x`, `j`, `k`, `l`, `q`, `r`, `u`, `digit3`, `digit5`, `digit6`, `digit7`, `digit8`, `digit9`, `f1`, `f8`, `f12`, `insert` | The key that chooses the item from anywhere in the window, with ShortcutModifiers; Other for none. A function key, alone or with Shift, always chooses it. A key that writes no character, such as Delete or Escape, chooses it when the control with the keyboard, a popup and a dialog did not use the key, so a text field keeps Delete. Letters and digits need Control or Alt. A text input keeps the Control keys it edits with, such as Control+C and Control+Left. An item that is disabled does not use the key. |
| `shortcutModifiers` | `none`, `shift`, `control`, `alt`, `meta`; several separated by commas | The modifiers held with ShortcutKey. Control is Command on macOS. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `swatch` | colour | The colour shown before the label in place of an icon, as 0xAARRGGBB, for an item that chooses a colour; 0 for none. |
| `text` | text | The label. An underscore before a character makes it the access key, shown underlined: in an open menu the key chooses the item, and with Alt it opens a menu bar's title. Two underscores write one. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Meter

A level within a range, such as storage used or reading time left, as a thick bar that is green, then amber from Warning, then red from Critical. Unlike a progress bar it measures a quantity, not work.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `critical` | number | The level from which the meter shows red, or NaN for never. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number; at least 0 | The most the level reaches; a lower most pulls the level down to it. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the meter measures, for screen readers, such as "Storage used". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number; at least 0 | The level, kept between 0 and the most. |
| `warning` | number | The level from which the meter shows amber, or NaN for never. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## NavigationView

Pages chosen from a list down the side, as a settings window or an app's main sections are: the list names each page by its Header, and the page chosen fills the room beside it. The list takes the keyboard and is read to screen readers as a list; the pages not chosen are neither drawn nor reached.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isPaneOpen` | true or false | Whether the list of pages shows; off gives the page the whole room. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number; at least -1 | The page shown, from 0 and kept within the pages; one set before the pages are added is kept within them once they are laid out. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The pages the user chooses. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## NumberBox

A number typed or stepped: a field with arrows at its end. The arrow keys, the page keys and the arrows step it; typed text that reads as a number in range sets it as it is typed, and Enter tidies the text.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `columns` | whole number; at least 1 | The width of the box in digits. |
| `decimals` | whole number; at least 0, at most 6 | The digits after the decimal point the value shows with. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The most value. |
| `minimum` | number | The least value. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `step` | number | The step of the arrows and arrow keys, which land on whole steps; 0 or less for none. A typed value is kept as it is. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | The value, kept within the range. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The changes the user makes, with the new value. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Pager

Moves through numbered pages of results: a previous arrow, the first and last page, the pages around the current one with gaps marked between, and a next arrow.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `page` | whole number; at least 1 | The current page, from 1 to PageCount. Setting it from code signals nothing. |
| `pageChanged` | signal of int | The pages the user goes to. |
| `pageCount` | whole number; at least 1 | The number of pages, at least 1. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What is paged, for screen readers, such as "Search results". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Popover

A small raised panel of controls opened under the element it belongs to, such as a zoom field under a toolbar button, with ShowPopover. It takes the keyboard while open; a press outside it or Escape closes it, and the keyboard goes back where it was. It is not placed in a layout's tree itself.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `closed` | signal of RxVoid | The times the popover closes, by the user or from code. |
| `dismissed` | signal of PopupDismissal | The times the popover closes with why: Escape, a press outside it, or code. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `leavesPointer` | true or false | Whether the popover leaves the pointer and the keyboard to what is beneath it, as a preview or a note beside the pointer does. Such a card does not stop the control under the pointer being hovered; Escape, a press anywhere or ClosePopover closes it, and a press also reaches what is under it. Put nothing in it that must be pressed, and nothing that is not available without it. Set it before the popover is shown. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `overAnchor` | true or false | Whether the popover opens directly over its anchor rather than below or above it. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ProgressBar

How far some work has gone.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isIndeterminate` | true or false | Whether how far the work has gone is not known, so a segment slides along the bar instead, or rests in its middle with motion reduced. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number; at least 0, at most 1 | How far the work has gone, from 0 to 1. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ProgressRing

How far work has gone, as a ring of dots that fill clockwise, for a small space such as beside a file's name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the work is, for screen readers, such as "Saving". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number; at least 0, at most 1 | How far the work has gone, from 0 to 1. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## PropertyGrid

Lists the properties of an object under their category headings with an editor beside each name, as a settings sheet does. Give it the object as its Target: the build writes how to read and write the object's properties, taking their names, headings and limits from the ComponentModel and DataAnnotations attributes on them. Edits are written to the object, and an object that reports its changes is followed. Add editors of your own with Editors.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `edited` | signal of IPropertyItem | Each property the user edits, once its new value is written. |
| `editors` | binding to PropertyEditorSet | The app's own editors, which come before those the grid comes with. Add them to the set before giving it to the grid. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `properties` | binding to IReadOnlyList<IPropertyItem> | The properties shown; setting a new list makes the editors again. Target sets it from an object. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `target` | binding to object | The object whose properties are shown, or null for none. Setting it sets Properties. Register the properties of a type the build did not see with PropertySources. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## RadioButton

One of a set of options of which one is chosen: the radio buttons of the same panel and group name.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `groupName` | text | The name of the set the option belongs to among the radio buttons of its panel; empty is a set too. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isChecked` | true or false | Whether the option is chosen. Setting it from code signals nothing. |
| `isCheckedChanged` | signal of bool | The changes the user makes, with the new value; an option the user's choice turns off signals false. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## RadioGroup

A column of radio buttons that is one choice: its SelectedIndex is the chosen button's place, so a layout binds the whole set to one number rather than each button to its own flag.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `selectedIndex` | whole number; at least -1 | The place of the chosen radio button among the group's radio buttons, or -1. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The choices the user makes. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## RangeSlider

A span chosen along a groove with two handles, as for a page range or a price filter: the lower handle never passes the upper. The keyboard moves one handle at a time; Tab goes from the lower handle to the upper before it leaves the control, and Shift+Tab back.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isUpperActive` | true or false | Whether the keyboard moves the upper handle rather than the lower. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `lower` | number | The lower end, kept between the least value and the upper end. Setting it from code signals nothing. |
| `lowerChanged` | signal of double | The changes the user makes to the lower end. |
| `maximum` | number | The most value; both ends are kept within the new range. |
| `minimum` | number | The least value; both ends are kept within the new range. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `showTicks` | true or false | Whether a tick marks each step, when there are few enough to read. |
| `step` | number | The step the arrow keys move by, and that the ends snap to; 0 or less for none. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `upper` | number | The upper end, kept between the lower end and the most value. Setting it from code signals nothing. |
| `upperChanged` | signal of double | The changes the user makes to the upper end. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Rating

A score out of a few stars, such as a review. A click or the arrow keys choose the stars; choosing the current score again clears it, so a score can go back to none.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isReadOnly` | true or false | Whether the score is only shown, so the user cannot change it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | whole number; at least 1, at most 10 | The number of stars, from 1 to 10. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What is rated, for screen readers, such as "Your rating". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | whole number; at least 0 | The score, kept from 0 to Maximum. Setting it from code signals nothing. |
| `valueChanged` | signal of int | The scores the user chooses. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## RichLabel

A paragraph that wraps to its width, with **strong** text, `code` in the fixed-width face and [links](target); a backslash shows the next character as it is. A click, or Enter or Space on the link the keyboard is on, signals the link's target through LinkActivated. Tab visits each link before it leaves the paragraph.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fontFamily` | `sans`, `serif`, `mono` | The kind of face the text is set in; strong text is bold in it and code stays fixed-width. |
| `fontSize` | number; at least 0 | The text size, in the unit of the window's body text; 0 uses the window's own size. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `highlights` | list of TextHighlight as an object of its members, or as text where it reads itself from text | The runs of characters drawn with a highlight behind them, such as search matches. Characters are counted in the PlainText and a label has one block, number 0, so a run with another block is ignored. |
| `ink` | colour | The colour of text that is not a link as 0xAARRGGBB, or 0 for the window's own. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `lineSpacing` | number; at least 1 | The distance from one line to the next as a multiple of the text's own line height; below 1 is taken as 1. |
| `linkActivated` | signal of string | The targets of the links the user opens. |
| `maxLineChars` | whole number; at least 0 | The most characters a line may hold, which keeps lines easy to follow on a wide window; 0 for the whole width. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `paper` | colour | The background colour as 0xAARRGGBB drawn behind the text, or 0 for none. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The marked text. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Row

A panel that lays its children out start to end.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ScrollBar

A scroll bar on its own, for content the app moves itself, such as a long list drawn in a canvas. Value is where the view starts and ViewportSize how much it shows, in the same units as Maximum.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVertical` | true or false | Whether the bar runs down rather than across. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number; at least 0 | The size of the whole, at least 0. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `step` | number; at least 0 | How far an arrow key moves the view. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number; at least 0 | Where the view starts, kept from 0 to Maximum less ViewportSize. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The moves the user makes, with where the view now starts. |
| `viewportSize` | number; at least 0 | How much of the whole the view shows, at least 0. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ScrollView

A column of controls taller than the room it is given, scrolled with the wheel, the scroll bar or by moving the keyboard to a control out of view. Give it a height, or a grow share in a column, so it has less room than its content.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `barVisibility` | `auto`, `always`, `hidden` | When the scroll bars show: when the content overflows, always, or never. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many children there are, each time less than another view of them is left, so that more can be added before the person gets there. It tells once until the content grows or the person moves away. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `scrollStep` | number; at least 0 | How far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `thumbSize` | number; at least 0 | The shortest the scroll bar's thumb gets, in device pixels, so it stays easy to grab; 0 for the theme's handle size. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## SegmentedControl

A choice of one from a few, shown as a row of joined buttons, the chosen one filled.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `items` | list of text | The segments' text. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `selectedIndex` | whole number; at least -1 | The chosen segment. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The choices the user makes. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Separator

A thin line that parts groups of controls, across a column or down a row.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Shape

A plain shape to decorate a layout: a rectangle, a rounded rectangle, an ellipse or a line. Rectangles are drawn from the cached corners every box uses; an ellipse or a line is drawn once for its size and colours and shown every frame after. A shape with no description is decoration that screen readers skip; give it one when the shape carries meaning.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `cornerRadius` | number; at least 0 | The corner radius of a rounded rectangle in device pixels, or NaN for the look's. |
| `description` | text | What the shape means, for screen readers; empty marks it as decoration. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fill` | colour | The inside colour as 0xAARRGGBB: 0 for the look's accent, and any colour with no alpha for no fill. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `rectangle`, `roundedRectangle`, `ellipse`, `line` | What the shape draws. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `stroke` | colour | The outline colour as 0xAARRGGBB: 0 for the look's outline, and any colour with no alpha for no outline. |
| `strokeWidth` | number; at least 0 | The outline thickness in device pixels; 0 or less draws no outline, and a line is drawn at least one pixel thick. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## SheetView

A scrolling, zooming view of an app's sheets, such as the pages of a document. The view lays the sheets out, scrolls them by the wheel, the keys, the scroll bars and a drag, zooms them by Control with the wheel or the keys around the point held still, and asks the shared SheetRenderer for the tiles in view and around it, showing a preview and then the last sharp scale until they arrive. The app only renders sheet regions through its ISheetSource, and draws over sheets through an ISheetOverlay.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `arrangement` | `column`, `spread`, `coveredSpread`, `row`, `wrapped` | How the sheets are set out. |
| `contextRequested` | signal of SheetPoint | The points a context menu is asked for, by a right click or from the keyboard at the middle of the view, signalled before the menu opens so a view model can fill the menu for what is under the point. A point beside the sheets is on no sheet. |
| `currentSheet` | whole number; at least 0 | The sheet in the middle of the view. Setting it from code scrolls to the sheet and signals nothing. |
| `currentSheetChanged` | signal of int | The sheets the user scrolls to. |
| `cursor` | `inherit`, `arrow`, `hand`, `cross`, `text`, `move`, `resizeAcross`, `resizeDown` | The pointer's shape over the sheets, which the app changes for what is under the pointer, such as a text beam over text or a hand over a link. Over the scroll bars, and while the sheets are moved, the view shows its own. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fit` | `none`, `width`, `page` | What the zoom follows as the view changes size. Zooming by hand lets go of a fit. |
| `goal` | SheetGoal as an object of its members, or as text where it reads itself from text | A place to go to, such as a search match or where someone stopped reading. Setting a new one scrolls there and leaves the zoom alone; a goal with another Version goes to the same place again. |
| `gridSpacing` | number; at least 0 | The sheet units between the lines of a grid drawn over the sheets, or 0 for none. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `hovered` | signal of SheetPoint | The points the pointer moves over while nothing is dragged and the overlay does not take the move, so the app can show what a click there would do. A point beside the sheets is on no sheet. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isPaged` | true or false | Whether one row shows at a time, as slides do: the wheel and the keys move within a row taller than the view and then turn to the next, the way Turn says. |
| `isRightToLeft` | true or false | Whether the sheets of a row run from right to left, as books in Arabic, Hebrew and Japanese do. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `label` | text | What screen readers call the view, such as the document's title. |
| `marks` | list of SheetMark as an object of its members, or as text where it reads itself from text | The areas drawn over the sheets, such as the matches of a search, in any order. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `overlay` | binding to ISheetOverlay | What the app draws over the sheets and how it takes the pointer on them, or null. |
| `pointerMode` | `pan`, `choose` | What a drag with the main button does: move the sheets, or choose a span over them. |
| `reader` | binding to ISheetReader | What tells a screen reader what is on the sheets, or null when they only have pictures. |
| `readingVersion` | whole number | A number the app changes when Reader would read the sheet shown differently: its text was found, the caret or the selection moved, or a field was filled in. A screen reader is then told what differs. |
| `renderer` | SheetRenderer as an object of its members, or as text where it reads itself from text | The renderer whose threads and cache the view's tiles come from. The app owns it and disposes it after the view. |
| `rotation` | `none`, `clockwise`, `upsideDown`, `counterClockwise` | How far round the sheets are shown. Points, marks and areas stay in the units of the sheet the way up its source has it, so an app does not turn anything itself; the source draws what Rotation asks for. |
| `ruler` | SheetRuler as an object of its members, or as text where it reads itself from text | The rulers along the top and left edges, or null for none. |
| `scrollSpeed` | number; at least 0 | How fast the view scrolls down by itself, in pixels a second at a display scale of one; 0 stands still. While motion is reduced it steps a line at a time at the same speed. At the end of the sheets the view sets it to 0 and signals that. |
| `scrollSpeedChanged` | signal of double | The scroll speeds the view sets itself: 0 at the end of the sheets. |
| `sheetClicked` | signal of SheetPoint | The points on sheets the user clicks without dragging, in sheet units from the sheet's top left corner. |
| `shownArea` | SheetArea as an object of its members, or as text where it reads itself from text | An area the view zooms and scrolls to fill itself with, as a zoom to area tool asks; the view lets go of a fit and signals the zoom as the user's. An area on no sheet or with no room does nothing. |
| `source` | binding to ISheetSource | The sheets shown, or null for none. A new source starts at its first sheet. |
| `spanChosen` | signal of SheetSpan | The spans the user drags while PointerMode chooses: one as the pointer moves, then a finished one when the button is let go. A press and release in one place is a click instead. |
| `spotChanged` | signal of SheetSpot | The places at the top of the view as it scrolls, however it got there, so the app can keep the reader's place. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `tone` | SheetTone as an object of its members, or as text where it reads itself from text | The paper and ink the sheets are rendered in. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `turn` | SheetTurn as an object of its members, or as text where it reads itself from text | How the view turns from one row to the next while one shows at a time. The default turns at once. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
| `zoom` | number; at least 0.05, at most 64 | The zoom, where 1 shows sheet units at 96 to the inch, from a twentieth to 64 times. Setting it from code holds the middle of the view and signals nothing. |
| `zoomChanged` | signal of double | The zooms the user makes. |

## ShortcutField

A field that records a keyboard shortcut, as a settings page for key bindings has. With the keyboard on it, the next key and the modifiers held with it become the shortcut, even one a menu uses; Backspace or Delete alone clears it, and Tab, Escape and Enter keep their usual meaning. It shows the shortcut as the platform writes shortcuts.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `cancelled` | signal of RxVoid | The presses of Escape that cancel a recording; it signals only when CancelsOnEscape is on. |
| `cancelsOnEscape` | true or false | Whether Escape on its own cancels the recording instead of keeping its usual meaning: the field signals Cancelled and takes the key, so Escape does not also close a dialog. Off by default. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `placeholder` | text | The hint shown while there is no shortcut, such as "Press a shortcut". |
| `shortcut` | KeyChord as an object of its members, or as text where it reads itself from text | The shortcut. Setting it from code signals nothing. |
| `shortcutChanged` | signal of KeyChord | The shortcuts the user records, including an empty one when they clear it. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the shortcut does, for screen readers, such as "Save shortcut". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Skeleton

Still grey shapes where content will be while it loads: lines of text, a block or a circle. It does not shimmer or pulse, so it draws no attention, and a screen reader hears that the content is loading.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `lines` | whole number; at least 1, at most 20 | The lines of a text skeleton, from 1 to 20. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `shape` | `text`, `block`, `circle` | The shape of the content it stands in for. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What is loading, for screen readers, such as "Loading comments". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Slider

A level chosen along a groove, between a least and a most value, in steps.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVertical` | true or false | Whether the slider runs up, with the least at the bottom, rather than across. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `maximum` | number | The most value; the value is kept within the new range. |
| `minimum` | number | The least value; the value is kept within the new range. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `showTicks` | true or false | Whether a tick marks each step, when there are few enough to read. |
| `step` | number | The step the arrow keys move by, and that the value snaps to; 0 or less for none. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `value` | number | The value, kept between the least and the most. Setting it from code signals nothing. |
| `valueChanged` | signal of double | The changes the user makes, with the new value. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Spacer

Empty room that takes a share of a panel's spare space, to push what follows it to the far end.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Sparkline

A tiny chart of one series, a line of text high with no axes or labels, to sit beside a figure or in a row. It is drawn once for the data and size, and a long series is cut to the pixels it has. Screen readers hear its words and a summary, such as "12 to 30, rising".

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fallingText` | text | What the summary says of values that ended lower than they began. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `line`, `area`, `bar` | How the values are drawn. |
| `noValuesText` | text | What the summary says when there is no value to show. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `risingText` | text | What the summary says of values that ended higher than they began. |
| `steadyText` | text | What the summary says of values that ended where they began. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | What the sparkline shows, for screen readers, such as "Daily visitors". |
| `toText` | text | The word between the least and the most value in the summary, such as "to". |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `values` | list of number | The values, left to right. The sparkline reads them where they are: after changing them in place, call Refresh or set a new list. A value that is not a finite number is skipped. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## SplitView

Two panes, its first two shown children, with a divider between them the user drags or moves with the arrow keys. The panes sit side by side, or one above the other when IsStacked is set.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `fixedPane` | `none`, `first`, `second` | The pane that keeps its size as the split view grows or shrinks, as a sidebar does. The other pane takes the change, and Position follows without a signal. With None both panes keep their share. |
| `fixedPaneSize` | number; at least 0 | The size of the pane FixedPane names, in units of the display scale. Bind it when several windows or tabs share one sidebar width, or to keep the width for next time. NaN takes the size from Position, and setting the position lets go of it. Setting it from code signals nothing. |
| `fixedPaneSizeChanged` | signal of double | The sizes the user gives the fixed pane by moving the divider. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isStacked` | true or false | Whether the panes sit one above the other rather than side by side. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `position` | number; at least 0, at most 1 | Where the divider is, as the share of the room the first pane takes, from 0 to 1. Setting it from code signals nothing. |
| `positionChanged` | signal of double | The moves the user makes, with the new position. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## StatusBar

A row of short facts along the foot of a window, such as the page shown or the zoom, on the header colours.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## StepIndicator

Shows where the user is in a task of several steps, as a wizard's step list does: each step numbered with its name under it, the steps done ticked, and a line joining them. The user can go back to a step done; with IsLinear off, to any step.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `current` | whole number; at least 0 | The step the user is on, from 0; the number of steps once every step is done. Setting it from code signals nothing. |
| `currentChanged` | signal of int | The steps the user goes to. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isLinear` | true or false | Whether the user can go back only to steps done; off lets them go to any step. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `steps` | list of text | The names of the steps, in order; at most twenty are shown. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Switch

An on or off setting that applies at once, drawn as a sliding switch with its label after it.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isOn` | true or false | Whether the setting is on. Setting it from code signals nothing. |
| `isOnChanged` | signal of bool | The changes the user makes, with the new value. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## SwitchView

Shows the one child whose name is asked for, and takes no room when there is none. Bind Shown to what the person is doing, and give each child the name of a task, to show the tool bar of that task and no other.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `shown` | text | The name of the child shown; empty, or a name no child has, shows nothing. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TabPage

One page of a TabView: a column of controls under a tab with its header.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `header` | text | The text of the page's tab. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `iconName` | text | The name of an icon in the window's icon sets, shown before the header. |
| `isClosable` | true or false | Whether the page's tab has a close button, which asks the tab view to close it. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `showText` | true or false | Whether the tab shows its header. A tab with only an icon keeps its header as its tool tip and the name screen readers speak. The header always shows when the tab has no icon. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TabView

Pages of controls of which one shows at a time, chosen from a strip of tabs. Add TabPage children; other children are ignored. Every page is measured, so the view keeps one size whichever page is open, but only the open page is laid out and drawn. Its context menu opens on its tabs, after ContextRequested says which, and not inside a page.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `addRequested` | signal of RxVoid | The times the user asks for another page with the button after the last tab. The app adds the page. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `canAddTabs` | true or false | Whether a button after the last tab asks for another page. It is for the pointer, so offer the same action from a menu or a shortcut as well. |
| `canReorderTabs` | true or false | Whether dragging a tab requests a reorder without selecting it. |
| `closeRequested` | signal of TabPage | The pages the user asks to close, by their close button, middle click or Delete on the strip. The app removes the page, or keeps it. |
| `contextRequested` | signal of TabContextRequest | Context requests on tab headers, such as right clicks. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `hoveredTabChanged` | signal of TabHover | Each change of HoveredTab: the pointer reaching or leaving a tab header, or a header moving under it. An app shows a preview from this; the keyboard opens a tab directly, so the preview needs to add nothing a tab's page does not show. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `reorderRequested` | signal of TabReorderRequest | The tab moves the user requests, without changing the order until the app accepts. |
| `selectedIndex` | whole number; at least -1 | The open page. Setting it from code signals nothing. |
| `selectedIndexChanged` | signal of int | The pages the user opens, by their place. |
| `showTabs` | true or false | Whether the strip of tabs is shown; without it only the open page is, as in a presentation. The keys that change page still work. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `tabStripTrailingSpace` | number | The space reserved at the end of the tab strip, in device pixels. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Table

Rows of text under column headings. Columns are as wide as their text needs, sampled from the first rows, and the last takes the room left. Clicking a heading asks for that order through Sorted; the app sorts its rows and gives them back, so the table never holds a second copy of the data.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the table shows a row for each item of a view model collection, with the text of each cell read through the members named, in the columns' order, following the collection's changes, with the selected item kept in step and a command run with each row opened.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `activated` | signal of int | The rows the user opens with Enter. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `barVisibility` | `auto`, `always`, `hidden` | When the scroll bar shows: when the rows overflow, always, or never. |
| `columns` | list of text | The column headings. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many items there are, each time the person nears the end of them, so that more can be added before they get there. It tells once until there are more items or the person moves away. |
| `followsSelection` | true or false | Whether the view scrolls to show a selection the app sets, as it does unless turned off. A view the user scrolls stays where it is until the selection moves again. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `loadAheadRows` | whole number; at least 0 | How many rows before the end EndNeared tells; 0 for as many as are in view. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `rows` | list of list of text | The rows, each a list of its cells' text in column order. |
| `scrollStep` | number | How far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows. |
| `selectedIndex` | whole number; at least -1 | The current row, or -1. Setting it from code signals nothing. One set before there are rows is taken once they arrive. |
| `selectedIndexChanged` | signal of int | The rows the user makes current. |
| `sortColumn` | whole number; at least -1 | The column the rows are ordered by, shown with an arrow on its heading, or -1. |
| `sortDescending` | true or false | Whether the order runs from the largest down. |
| `sorted` | signal of TableSort | The orders the user asks for by clicking a heading: the same heading again turns the order round. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `thumbSize` | number | The shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## Tag

A short word in a rounded box, such as a label on a file or a filter. A checkable tag turns on and off like a check box, and a removable one shows a cross that removes it; Delete or Backspace removes it from the keyboard.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isCheckable` | true or false | Whether a click turns the tag on and off. |
| `isChecked` | true or false | Whether a checkable tag is on. Setting it from code signals nothing. |
| `isCheckedChanged` | signal of bool | The changes the user makes to a checkable tag, with the new value. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isRemovable` | true or false | Whether the tag shows a cross that removes it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `removed` | signal of RxVoid | A signal each time the user removes the tag. The app takes it away; the tag stays until then. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The word. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TextField

A one-line text field.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `allowedCharacters` | text | The characters the text takes, written as the characters themselves and runs such as a-z0-9_. A backslash makes the next character stand for itself, as in 0-9\-, and a dash first or last is a dash. It applies as well as CharacterSet and the mask. Empty takes any. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `casing` | `none`, `upper`, `lower` | The case letters are given as they are put in, by the invariant culture. Text set from code is given it too. |
| `characterSet` | `any`, `digits`, `letters`, `lettersOrDigits`, `hexadecimal`, `decimalNumber`, `printableAscii` | The named set of characters the text takes. A character outside it is left out of what is typed, pasted or dropped, and out of text set from code. It applies as well as AllowedCharacters and the mask. Line breaks in a field of several lines are always taken. |
| `columns` | whole number; at least 1 | The width of the field in average characters, used when it is measured. |
| `contentHints` | `none`, `completion`, `spellcheck`, `autoCapitalization`, `lowercase`, `uppercase`, `titlecase`, `hiddenText`, `sensitiveData`, `latin`, `multiline`; several separated by commas | How the input method should treat the text, beside what the field's kind and casing already say. |
| `contentPurpose` | `normal`, `alpha`, `digits`, `number`, `phone`, `url`, `email`, `name`, `password`, `pin`, `date`, `time`, `dateTime`, `terminal` | What the text is for, told to the desktop's input method. A password field says so by its kind. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `editHandler` | binding to TextEditHandler | The handler asked about each edit that changes the text, after the mask and the rules have shaped it and before it lands: it can accept the edit, refuse it, or replace its inserted text. null asks nothing. A view model gives it with a binding. |
| `error` | text | Why the text is not valid, shown under the field in the warning colour with the field outlined, and read to screen readers; empty when it is valid. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isReadOnly` | true or false | Whether the user can select and copy the text but not change it. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `kind` | `text`, `password`, `search`, `multiLine` | What the field holds: plain text, a password, or a search. |
| `mask` | text | The mask the text keeps to, as a masked text box's: 0 a digit and 9 an optional one, L a letter and ? an optional one, A a letter or digit and a an optional one, & any character and C an optional one, \ before a character to write it as it is, and any other character written as it is. Empty places show _. Empty for no mask. |
| `maxLength` | whole number; at least 0 | The most text elements the text holds, a text element being what a reader sees as one character, such as a letter with its accents or a character outside the Basic Multilingual Plane. Typing and pasting stop at the limit, and text set from code is cut to it. 0 or less for no limit. A mask fixes the length itself, so the limit is not used while there is one. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `placeholder` | text | The hint shown while the field is empty. |
| `refusalMessage` | text | The words a screen reader speaks when part of an edit is kept out, once for each run of refused edits. Empty uses plain words for the cause, such as "Only digits are allowed."; set it to speak in the reader's language. |
| `rows` | whole number; at least 1 | The number of lines a multi-line field shows before it scrolls. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `submitted` | signal of string | The text each time the user presses Enter in a field of one line, as a search box or a page number box needs. Enter does not press the window's default button while something follows this. |
| `suggestions` | list of text | The suggestions offered as the user types: those that hold the text open in a list under the field, as an auto-complete box or an editable combo box does. Empty offers none. |
| `takesFocusWhenShown` | true or false | Whether the field takes the keyboard each time it comes into view in an open window, as the box of a find bar does. |
| `text` | text | The text. Setting it from code signals nothing and puts the caret at the end. |
| `textChanged` | signal of string | The edits the user makes, with the new text. Text set from code is not signalled, so a binding never echoes. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TileView

Tiles in rows that fill the view's width, such as page thumbnails or file icons. Only the rows in view are drawn, and a picture's surface is let go when its tile scrolls out of view, so a thousand tiles hold only the memory of the ones shown. The arrows move across and down, and Enter opens the current tile. With isMultiSelect each tile has a check box, so several can be chosen: a click on the box or Space turns a check over, and Shift extends the checks from the last tile turned over.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemList`: the view shows a tile for each item of a view model collection, its caption and picture read through the members named, following the collection's changes, with the selected item kept in step and a command run with each tile opened.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `activated` | signal of int | The tiles the user opens with Enter. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `barVisibility` | `auto`, `always`, `hidden` | When the scroll bar shows: when the rows overflow, always, or never. |
| `checkedIndices` | list of whole number | The checked tiles, in order. Setting them from code signals nothing. |
| `checkedIndicesChanged` | signal of IReadOnlyList<int> | The checked tiles each time the user checks or clears some. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many items there are, each time the person nears the end of them, so that more can be added before they get there. It tells once until there are more items or the person moves away. |
| `followsSelection` | true or false | Whether the view scrolls to show a selection the app sets, as it does unless turned off. A view the user scrolls stays where it is until the selection moves again. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isMultiSelect` | true or false | Whether each tile has a check box, so several can be chosen: a click on the box or Space turns the current tile's check over, and Shift checks the tiles from the last one turned over. The current tile is still SelectedIndex. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `loadAheadRows` | whole number; at least 0 | How many rows before the end EndNeared tells; 0 for as many as are in view. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `scrollStep` | number | How far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows. |
| `selectedIndex` | whole number; at least -1 | The current tile, or -1. Setting it from code signals nothing. One set before there are tiles is taken once they arrive. |
| `selectedIndexChanged` | signal of int | The tiles the user makes current. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `thumbSize` | number | The shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size. |
| `tileSize` | whole number; at least 1 | The side of the square each picture is fitted into, in device pixels. |
| `tiles` | list of Tile as an object of its members, or as text where it reads itself from text | The tiles. A list of the same length, such as one with a picture that has just arrived, keeps the current tile, the checks, the scroll and the keyboard; a shorter one drops the checks past its end. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TimePicker

A time of day as hours and minutes, in the culture's 12 or 24 hour form, with a stepper. Up and Down change the part the keyboard is on, minutes by MinuteStep; Left and Right move between the parts; digits type into the part.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `minuteStep` | whole number; at least 1, at most 30 | The minutes Up and Down move. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `time` | time, such as 14:30 | The time, or null for none. Setting it from code signals nothing. |
| `timeChanged` | signal of TimeOnly | The times the user sets. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## ToolBar

A row of tool buttons and other controls across a window, on the header colours. Buttons that do not fit move into a menu at the bar's end, or onto another row when Wrap is on.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
| `wrap` | true or false | Whether commands flow to another row when the bar is too narrow, instead of into a menu. |

## ToolButton

A flat button of a tool bar, with a glyph, a label or both; it can stay pressed as an option that is on or off.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`iconSource`: declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `clicked` | signal of RxVoid | The presses. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `glyph` | `none`, `check`, `dash`, `chevronDown`, `chevronUp`, `chevronLeft`, `chevronRight`, `close`, `dot`, `plus`, `minus`, `star`, `starOutline`, `circleMask` | The glyph, or None. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `icon` | binding to IToolIcon | The app-owned icon, which takes precedence over the built-in glyph. |
| `iconName` | text | The name of an icon in the window's icon sets, such as one an icons member of the layout declares. It takes precedence over the built-in glyph, which shows when no set has an icon of the name. |
| `isChecked` | true or false | Whether a toggle is on. Setting it from code signals nothing. |
| `isCheckedChanged` | signal of bool | The changes the user makes to a toggle. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isToggle` | true or false | Whether the button stays pressed while on, as an option. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `showText` | true or false | Whether to draw the text beside the icon without changing the accessible name. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `text` | text | The label; empty for a glyph alone, which then needs a tool tip. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## TreeView

Nested items that open and close, such as folders or chapters. The arrows move through the shown items, Right opens one or steps into it, Left closes one or steps out to its parent, and Enter opens the item as the app sees fit.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`itemTree`: the tree shows a row for each item of a view model tree, its text and the items under it read through the members named, with the open items and the selected item kept in step.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `activated` | signal of TreeNode | The items the user opens with Enter. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `barVisibility` | `auto`, `always`, `hidden` | When the scroll bar shows: when the rows overflow, always, or never. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `endNeared` | signal of int | A signal of how many items there are, each time the person nears the end of them, so that more can be added before they get there. It tells once until there are more items or the person moves away. |
| `expandedChanged` | signal of TreeNode | The items that open and close, by the user or from code. |
| `followsSelection` | true or false | Whether the view scrolls to show a selection the app sets, as it does unless turned off. A view the user scrolls stays where it is until the selection moves again. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `loadAheadRows` | whole number; at least 0 | How many rows before the end EndNeared tells; 0 for as many as are in view. |
| `loadingText` | text | The words of a row that stands for items still to come. |
| `moreShown` | signal of TreeNode | The nodes that stand for children still to come, each time one comes into view. See IsMore. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `roots` | list of TreeNode as an object of its members, or as text where it reads itself from text | The items at the top of the tree. |
| `scrollStep` | number | How far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows. |
| `selectedNode` | TreeNode as an object of its members, or as text where it reads itself from text | The current item, or null. Setting it from code signals nothing. |
| `selectedNodeChanged` | signal of TreeNode | The items the user makes current. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `thumbSize` | number | The shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `visibleRows` | whole number | The number of rows the view asks room for. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |

## WrapPanel

A panel that places its children left to right and starts a new row when the next child does not fit, like a line of words. Each child keeps the size it asks for. Use it for chips, tags, buttons or thumbnails whose number changes.

`contextMenu`: the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.

`children`: The elements inside, in order; see the element's own description for what it expects.

`itemViews`, `contentView`: the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.

| Member | Takes | Description |
| --- | --- | --- |
| `accessibleDescription` | text | What the element is or holds, spoken after its name; empty to use its tool tip. |
| `accessibleHeadingLevel` | whole number; at least 0, at most 6 | The heading level of a label, 1 for the window's title to 6; 0 takes the level of its kind. |
| `accessibleHint` | text | What happens when the element is used, spoken last; empty for none. |
| `accessibleLandmark` | `none`, `main`, `navigation`, `search`, `form`, `region` | The part of the window a panel holds, which a screen reader user can jump to. |
| `accessibleName` | text | The name screen readers speak for the element; empty to use its text, the label before it or its tool tip. |
| `announcesChanges` | true or false | Whether screen readers speak new words in the element as they appear, as they do for a status bar. |
| `dock` | `none`, `top`, `bottom`, `left`, `right` | The edge of a dock panel the element keeps to; None takes the room the docked elements leave. |
| `grow` | number; at least 0 | The share of a panel's spare room along its direction the element takes; 0 takes none. |
| `height` | number; at least 0 | The height asked for in device pixels, or NaN to take the measured height. |
| `isDecorative` | true or false | Whether the element only decorates, so screen readers pass over it and what is in it. It has no effect on an element that holds something the keyboard can reach. |
| `isEnabled` | true or false | Whether the element can be used. A disabled element keeps its place and fades. |
| `isVisible` | true or false | Whether the element is shown and takes room. |
| `offsetX` | number | How far right of its place the element is drawn and used, in device pixels; what is around it stays put. |
| `offsetY` | number | How far below its place the element is drawn and used, in device pixels; what is around it stays put. |
| `opacity` | number; at least 0, at most 1 | How solid the element and everything in it are drawn, from 0, not drawn at all, to 1. It keeps its room and can still be used and read, so hide an element nobody should use with IsVisible. |
| `padding` | number; at least 0 | The space inside the panel's edge in device pixels, or NaN for the panel's own default. |
| `spacing` | number; at least 0 | The space between children in device pixels, or NaN for the look's spacing. |
| `style` | text | The name of the style the element and everything in it are drawn with, one of the window's Styles; empty for none. A style inside another adds to it. |
| `toolTip` | text | The tip shown when the pointer rests on the element; empty for none. |
| `width` | number; at least 0 | The width asked for in device pixels, or NaN to take the measured width. |
