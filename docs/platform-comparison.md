# HyperPresentation against the platform toolkits

HyperPresentation draws its own controls, so an app looks and behaves the same on Linux, Windows and macOS. This page sets the common
controls of AppKit (macOS), WinUI and the Win32 common controls (Windows), and Qt/KDE and GTK (Linux) beside HyperPresentation's
element, and lists the platform conventions HyperPresentation follows where the platforms differ.

HyperPresentation is deliberately opinionated: one calm look, a few styling choices (colour scheme, text size, density), and no
per-control templates. What it trades for that is speed and memory: frames of kept controls allocate nothing, lists and
tables only draw what shows, and drawn text and shapes are cached on the GPU or CPU backend.

## Controls

| Control | macOS (AppKit) | Windows (WinUI / Win32) | Linux (Qt / GTK) | HyperPresentation element |
| --- | --- | --- | --- | --- |
| Text label | `NSTextField` (label) | `TextBlock` / `STATIC` | `QLabel` / `GtkLabel` | `Label` |
| Push button | `NSButton` | `Button` / `BUTTON` | `QPushButton` / `GtkButton` | `Button` |
| Link | `NSButton` (link) / `NSTextField` link | `HyperlinkButton` / `SysLink` | `QLabel` link / `GtkLinkButton` | `Link` |
| Check box | `NSButton` (check) | `CheckBox` | `QCheckBox` / `GtkCheckButton` | `CheckBox` |
| Radio button | `NSButton` (radio) | `RadioButton` | `QRadioButton` / `GtkCheckButton` group | `RadioButton` |
| On/off switch | `NSSwitch` | `ToggleSwitch` | `GtkSwitch` (KDE uses check boxes) | `Switch` |
| Segmented choice | `NSSegmentedControl` | `RadioButtons` / `SelectorBar` | `QButtonGroup` / `GtkToggleButton` group | `SegmentedControl` |
| One-line text | `NSTextField` | `TextBox` / `EDIT` | `QLineEdit` / `GtkEntry` | `TextField` |
| Password | `NSSecureTextField` | `PasswordBox` | `QLineEdit` (password) / `GtkPasswordEntry` | `TextField` with `kind: password`; never copied or cut |
| Search | `NSSearchField` | `AutoSuggestBox` | `QLineEdit` (clear button) / `GtkSearchEntry` | `TextField` with `kind: search`; a clear button, Escape clears |
| Multi-line text | `NSTextView` | `TextBox` (multi-line) | `QPlainTextEdit` / `GtkTextView` | `TextField` with `kind: multiLine` and `rows`, as WinUI's `TextBox` does |
| Number | `NSTextField` + `NSStepper` | `NumberBox` | `QSpinBox` / `GtkSpinButton` | `NumberBox` |
| Slider | `NSSlider` | `Slider` / `TRACKBAR` | `QSlider` / `GtkScale` | `Slider` |
| Progress | `NSProgressIndicator` (bar) | `ProgressBar` | `QProgressBar` / `GtkProgressBar` | `ProgressBar` |
| Busy indicator | `NSProgressIndicator` (spinning) | `ProgressRing` | `QProgressBar` busy / `GtkSpinner` | `BusyIndicator` |
| Drop-down choice | `NSPopUpButton` | `ComboBox` | `QComboBox` / `GtkDropDown` | `ComboBox` |
| List | `NSTableView` (one column) | `ListView` / `LISTBOX` | `QListView` / `GtkListView` | `ListView` |
| Tree | `NSOutlineView` | `TreeView` | `QTreeView` / `GtkTreeView` | `TreeView` |
| Table | `NSTableView` | `DataGrid` / `ListView` (details) | `QTableView` / `GtkColumnView` | `Table` |
| Date | `NSDatePicker` | `CalendarDatePicker` / `DATETIMEPICK` | `QDateEdit` / `GtkCalendar` | `DatePicker`, or `CalendarView` inline |
| Colour | `NSColorWell` | `ColorPicker`: named swatches, with a custom swatch that opens a free `ColorEditor` (HSV, HSL, RGB, square or wheel) | `QColorDialog` / `GtkColorButton` | `ColorPicker`, `ColorEditor` |
| Image | `NSImageView` | `Image` | `QLabel` pixmap / `GtkPicture` | `ImageView` |
| Breadcrumb | `NSPathControl` | `BreadcrumbBar` | `KUrlNavigator` / path bar | `Breadcrumb` |
| Card | (custom `NSBox`) | `Expander`-less card styles | `QFrame` / `AdwPreferencesGroup` | `Card` |
| Accordion | (stacked `NSDisclosure`) | `Expander` set | `QToolBox` / `GtkExpander` set | `Accordion` |
| Badge | dock / `NSButton` badge | `InfoBadge` | (none) / `AdwBadge`-style labels | `Badge` |
| Determinate ring | `NSProgressIndicator` (circular) | `ProgressRing` | `KBusyIndicator` / `GtkSpinner` | `ProgressRing`; `BusyIndicator` when unknown |
| Level | `NSLevelIndicator` | (none) | `QProgressBar` styled / `GtkLevelBar` | `Meter` |
| Toast | (notifications) | `TeachingTip` / app notifications | `KNotification` / `AdwToast` | `host.ShowToast` |
| Popover | `NSPopover` | `Flyout` | `QMenu` widget / `GtkPopover` | `Popover` with `host.ShowPopover` |
| Empty view | (custom) | (custom) | `KPlaceholderWidget`-style / `AdwStatusPage` | `EmptyState` |
| Pages, zoomable | `PDFView` / `NSScrollView` with magnification | `ScrollViewer` with `ZoomMode` | `QPdfView` / `QGraphicsView`; `GtkScrolledWindow` around a drawing area | `SheetView`: tiled, threaded, any app source |
| Tool tip | `toolTip` | `ToolTip` | `QToolTip` / tooltip | `toolTip` on every element |
| Notice | (none; sheets) | `InfoBar` | `KMessageWidget` / `AdwBanner` | `InfoBar` |
| Separator | `NSBox` (separator) | `MenuFlyoutSeparator` / line | `QFrame` line / `GtkSeparator` | `Separator` |

## Containers and windows

| Container | macOS (AppKit) | Windows (WinUI / Win32) | Linux (Qt / GTK) | HyperPresentation element |
| --- | --- | --- | --- | --- |
| Stack | `NSStackView` | `StackPanel` | `QBoxLayout` / `GtkBox` | `Column`, `Row` |
| Flexible space | stack gravity | `Grid` star size | `addStretch` / `hexpand` | `Spacer`, `grow` |
| Grid | `NSGridView` | `Grid` | `QGridLayout` / `GtkGrid` | `Grid` |
| Group box | `NSBox` | (`Expander`) / `GROUPBOX` | `QGroupBox` / `GtkFrame` | `Group` |
| Disclosure | disclosure triangle | `Expander` | `QToolBox` / `GtkExpander` | `Expander` |
| Tabs | `NSTabView` | `TabView` / `Pivot` | `QTabWidget` / `GtkNotebook` | `TabView`, `TabPage` |
| Split panes | `NSSplitView` | `SplitView` | `QSplitter` / `GtkPaned` | `SplitView` |
| Scrolling | `NSScrollView` | `ScrollViewer` | `QScrollArea` / `GtkScrolledWindow` | `ScrollView` |
| Tool bar | `NSToolbar` | `CommandBar` | `QToolBar` / `GtkHeaderBar` | `ToolBar`, `ToolButton` |
| Status bar | (none) | (status bar) | `QStatusBar` / `GtkStatusbar` | `StatusBar` |
| Menu bar | global menu bar | `MenuBar` | `QMenuBar` / `GtkPopoverMenuBar` | `MenuBar`, `MenuItem` |
| Context menu | `NSMenu` | `MenuFlyout` | `QMenu` / `GtkPopoverMenu` | `Menu` with `host.ShowMenu` |
| Modal dialog | sheet / `NSAlert` | `ContentDialog` | `QDialog` / `AdwDialog` | `Dialog` with `host.ShowDialog` |

## Conventions that differ, and what HyperPresentation does

| Convention | macOS | Windows | Linux (KDE / GNOME) | HyperPresentation |
| --- | --- | --- | --- | --- |
| Shortcut modifier | Command | Control | Control | The macOS layer reports Command as Control, so `control` in a shortcut is the shortcut key everywhere |
| Shortcut labels | `⇧⌘S` | `Ctrl+Shift+S` | `Ctrl+Shift+S` | A menu item with a key and no label writes one the platform's way |
| Command with arrows | line and text ends | (none) | (none) | Command+Left and Right go to a line's ends, Up and Down to the text's, on macOS |
| Dialog buttons | Cancel left of OK, OK last | OK left of Cancel | OK left of Cancel (KDE), OK last (GNOME) | `DialogButtons` puts the default button first or last for the platform, all buttons one width |
| Default button | blue fill, Return | accent outline, Enter | accent, Enter | accent tint and a tick-free fill; Enter presses it |
| Focus ring | blue halo | dotted / two-tone | accent outline | two-pixel accent ring, shown after keyboard moves |
| Menu bar | one global bar | in the window | in the window | in the window; the app can also feed the native global menu through `INativeMenuBar` |
| Moving by word | Option+arrows | Control+arrows | Control+arrows | Option on macOS, Control elsewhere, from `ElementHost.Conventions` |
| Scrolling | natural, overlay scroll bars | wheel, solid scroll bars | wheel, slim bars | slim rounded bars that light when pointed at |
| Screen reader | VoiceOver through NSAccessibility | Narrator and NVDA through UI Automation | Orca through AT-SPI | the element tree with every role named on all three, a test checking each on its platform |
| Pointer shapes | NSCursor | system cursors | X11 cursor font; Wayland cursor shape protocol | text beam over fields, two-headed arrows over dividers, drawn from the desktop's theme |
| Tool tips | after a rest | after a rest | after a rest | after 700 ms of rest |
| Switch vs check box | switches for settings | toggle switches for settings | check boxes (KDE), switches (GNOME) | both; switches for settings that apply at once |

Each platform package gives its windows their conventions (`IPlatformWindow.Traits`), the Linux one by reading `XDG_CURRENT_DESKTOP`.
A window sets `ElementHost.Conventions` from them; set it to another platform's to check that platform's behaviour on one machine.
A host with no window uses GNOME's.
