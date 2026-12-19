# Screen readers and magnifiers

Every control publishes its name, role, state, value and actions. Screen readers reach that tree through AT-SPI on Linux, UI Automation on Windows and NSAccessibility on macOS.

## Tell readers more than the screen shows

Every element, including the controls you write yourself, takes these. Set them in a layout, bind them, or set them from C#.

| Layout name | C# | Use it for |
| --- | --- | --- |
| `accessibleName` | `AccessibleName` | The name spoken first. Set it when the element shows only a picture. |
| `accessibleDescription` | `AccessibleDescription` | What the element is or holds. |
| `accessibleHint` | `AccessibleHint` | What happens when it is used. |
| `accessibleHeadingLevel` | `AccessibleHeadingLevel` | Makes a label a heading, from 1 to 6. |
| `accessibleLandmark` | `AccessibleLandmark` | Marks a panel as a part of the window users can jump to: `main`, `navigation`, `search`, `form` or `region`. |
| `isDecorative` | `IsDecorative` | Leaves out an element that says nothing useful. |
| `announcesChanges` | `AnnouncesChanges` | Speaks new words as they appear, such as a count of results. |

```json
{
  "type": "Column",
  "accessibleLandmark": "search",
  "accessibleName": "Find in the document",
  "children": [
    { "type": "Label", "text": "Words" },
    { "type": "TextField", "name": "words", "accessibleHint": "Finds the words as you type" },
    { "type": "Label", "text": { "bind": "ResultCount" }, "announcesChanges": true }
  ]
}
```

```csharp
var save = new ToolButton { IconName = "save", AccessibleName = "Save", AccessibleHint = "Writes the file to its folder" };
```

### What you get without setting anything

- **Name:** the element's text, else the label just before it in its panel, else its tool tip.
- **Description:** the tool tip. A text field says its error first, and then your description.
- **Label link:** a field and the label before it point at each other.
- **Keys:** a menu item tells its access key and its shortcut.
- **Identifier:** the element's `name`, which test tools can find it by.

`isDecorative` has no effect on an element that holds something the keyboard can reach, so a user is never left on a control that cannot be read.

### What each platform does with them

| | Linux (AT-SPI) | Windows (UI Automation) | macOS (NSAccessibility) |
| --- | --- | --- | --- |
| Name | `Name` | `Name` | Label |
| Description | `Description` | `FullDescription` | Help |
| Hint | `HelpText` | `HelpText` | Help, after the description |
| Heading level | `level` attribute | `HeadingLevel` | Heading role, with the level as its value |
| Landmark | `xml-roles` attribute | `LandmarkType` | Landmark subrole; a form is a region |
| Label link | `LABELLED_BY` and `LABEL_FOR` | `LabeledBy` | Not sent; the name already has the label's words |
| Access key and shortcut | `GetKeyBinding` | `AccessKey` and `AcceleratorKey` | Not sent; AppKit has no setting for them |
| Identifier | `AccessibleId` | `AutomationId` | Not sent; the toolkit uses that setting itself |

Windows has one help text, so an element with a description and no hint gives its description there as well.

## Screen magnifiers on Linux

KWin's zoom can follow two things: the text cursor and keyboard focus. They work differently on Wayland.

### The text cursor

The zoom follows the text cursor in text fields. The window tells KWin where the cursor is through the Wayland `zwp_text_input_v3` protocol, when a field takes focus and each time the cursor moves.

One gap remains on compositors that offer only version 1 of the protocol. KWin reads the first position before it has turned text input on, so its zoom starts following at the first cursor move. Version 2 does not have this gap.

A read-only field is followed only where the compositor offers version 2 of the protocol. Version 2 lets the window say where the cursor is without asking for the on-screen keyboard. In version 1, turning text input on asks for the keyboard, so read-only fields are left off there.

The protocol has no way to say that a field is read-only. An input method, such as one for Chinese or Japanese, can therefore still react to keys pressed in a read-only field. The field takes none of the text.

### Keyboard focus

The KWin zoom does not follow keyboard focus on controls such as buttons, check boxes and lists. This applies to every application on Wayland, and an application cannot change it.

KWin 6.8.4 turns its focus tracking off on Wayland because the accessibility library it uses can lock up the compositor. See `ZoomEffect::trackFocus` in [`src/plugins/zoom/zoom.cpp`](https://invent.kde.org/plasma/kwin/-/blob/v6.8.4/src/plugins/zoom/zoom.cpp). It can be forced on by setting `KWIN_WAYLAND_ZOOM_FORCE_LEGACY_FOCUS_TRACKING=1` in the environment KWin starts with. That is a KWin setting for the whole session, with the lock-up risk its authors describe, and we have not tested it.

The pointer is followed as usual, so a magnifier user can find the focused control by moving the pointer.
