<p align="center">
  <img src="icons/HyperPresentation-512.png" alt="HyperPresentation logo" width="160" />
</p>

# HyperPresentation

HyperPresentation is a fast, toolkit-free UI framework for .NET on Linux, Windows and macOS. It opens native windows, renders with the GPU or a managed CPU fallback, handles keyboard and pointer input, and publishes your UI to native screen readers with no XAML, no GTK, no Qt and no reflection.

Use the low-level windowing layer to draw your own pixels, or add `HyperPresentation.Controls` and `HyperPresentation.App` for 80 calm, accessible controls and `*.ui.json` views compiled to C# at build time for trimming and Native AOT.

![A window with menus, a tool bar with coloured icons, the bar of a drawing task with its colour menu open, a message band and a side panel](docs/images/window-dark.png)

The window above is drawn by the toolkit, the same on every system. Each system adds its own native frame and puts dialog buttons in its own order: Save before Cancel on Windows, and Cancel before Save on GNOME and macOS.

## Why HyperPresentation

- **Native everywhere:** Wayland and X11 on Linux, Win32 on Windows, and Cocoa on macOS.
- **GPU first, CPU ready:** Vulkan, Direct3D 11, Direct3D 12 and Metal, with automatic fallback to a managed CPU renderer.
- **Built-in accessibility:** One `IAccessibleTree` drives AT-SPI (Orca), UI Automation (Narrator, NVDA, JAWS) and NSAccessibility (VoiceOver). See [screen readers and magnifiers](docs/accessibility.md) for what a magnifier can follow.
- **Calm, adjustable controls:** Rounded frames, clear focus rings, high-contrast text, live dark mode and scalable text metrics.
- **Compile-time JSON layouts:** A Roslyn source generator turns `*.ui.json` files into strongly typed C# views with zero runtime parsing.
- **Tests that use the app:** `HyperPresentation.Automation` runs the controls with no display, or in a real window, and drives them by what a person sees, waiting for each control to be ready. See [test an app by driving it](docs/automation.md).
- **Zero-allocation hot paths:** Trim and Native AOT safe, targeting `net10.0` and `net11.0`, with zero allocations on steady frames.

## Guides

Each guide does one job, with layouts and C# you can copy. The build checks every example.

| I want to | Read |
| --- | --- |
| Lay out a window with menus, tool bars and bars that change with the task | [Menus, tool bars and modes](docs/menus-and-tool-bars.md) |
| Ask a question, show a notice or pick a file | [Messages and dialogs](docs/messages-and-dialogs.md) |
| Collect and check what people type | [Forms](docs/forms.md) |
| Let people change the settings of an object | [Show an object's settings](docs/property-grid.md) |
| Show a list, a table or a tree | [Lists, tables and trees](docs/lists-and-data.md) |
| Give the app its own colours, or style one control | [Change how an app looks](docs/theming.md) |
| Make my own control | [Your own controls](docs/custom-controls.md) |
| Use the source generator in my own classes | [Let the build write your code](docs/source-generator.md) |
| Build in C# instead of JSON | [Build controls in code](docs/fluent-builders.md) |
| Show pages, slides or large pictures | [Pages, slides and large pictures](docs/sheets.md) |
| Fade or slide something | [Animation](docs/animation.md) |
| Let people change the keys | [Key bindings](docs/key-bindings.md) |
| Act when a window is resized, loses the keyboard or closes | [Window events](docs/window-events.md) |
| Act when a property of a control changes | [Follow a control's properties](docs/property-changes.md) |
| Work well with screen readers | [Accessibility](docs/accessibility.md) |
| Test my app by clicking and typing in it, with no display | [Test an app by driving it](docs/automation.md) |
| Run my app in a web page | [Running in a browser](docs/browser.md) |
| Name the app, its icon and its file types | [Describe your app](docs/app-description.md) |
| Keep settings, recent files and window places | [Saved app state](docs/app-state.md) |
| Look up a layout member | [Layouts](docs/layouts.md) and [layout elements](docs/layout-elements.md) |

## How the framework fits together

Pick the level your application needs. Every upper layer builds cleanly on the contracts below it.

```mermaid
flowchart TB
    App["HyperPresentation.App (UiApp, UiWindow, native dialogs)"]
    Controls["HyperPresentation.Controls (80 elements, palettes, *.ui.json generator)"]
    Text["HyperPresentation.Text (TrueType/OpenType shaper, bundled fonts, glyph cache)"]
    Windowing["HyperPresentation.Windowing (IPlatformWindow, IRenderBackend, IAccessibilityBridge)"]
    Core["HyperPresentation.Core (LayoutRect, Key, AccessibleNode, pixel surfaces)"]
    Linux["Platform.Linux (Wayland, X11, AT-SPI)"]
    Windows["Platform.Windows (Win32, UI Automation)"]
    Mac["Platform.MacOS (Cocoa, NSAccessibility)"]
    Render["Rendering: Vulkan | Direct3D 11 & 12 | Metal | Cpu"]

    App --> Controls
    Controls --> Text
    Controls --> Windowing
    Text --> Windowing
    Windowing --> Core
    Linux --> Windowing
    Windows --> Windowing
    Mac --> Windowing
    Linux --> Render
    Windows --> Render
    Mac --> Render
```

| Layer | Use it when you want to |
| --- | --- |
| `HyperPresentation.App` | Run an element tree or JSON layout in a native window (`UiApp.Attach`). |
| `HyperPresentation.Controls` | Build forms, menus, tables, trees, dialogs and paged `SheetView` views in code or `*.ui.json`. |
| `HyperPresentation.Text` | Measure, shape and draw crisp cached text without native font libraries. |
| `HyperPresentation.Windowing` | Own the frame loop yourself over `IPlatformWindow`, `IFramePass` and `IAccessibilityBridge`. |
| `HyperPresentation.Core` | Share geometry, input types, pixel surfaces and accessibility nodes across libraries. |

## Packages

An application normally installs `HyperPresentation.App` (or `HyperPresentation.Controls`) together with the platform packages for the operating systems it ships on. Each platform package brings in its render backends automatically.

The source generator and its analyzers are inside `HyperPresentation.Controls`. Every project that uses one of these packages gets them, and so does every project that uses that project. To keep them to one project, add `PrivateAssets="all"` to its reference: see [who gets the generator](docs/source-generator.md#who-gets-the-generator).

| Package | Purpose |
| --- | --- |
| `HyperPresentation.App` | One-call application host (`UiApp`, `UiWindow`) plus native message, file and colour dialogs. |
| `HyperPresentation.Controls` | 80 UI elements, Soft and KDE Breeze palettes, painters, and the `*.ui.json` C# source generator. |
| `HyperPresentation.Text` | Managed TrueType/OpenType parser, script shaper, bundled Arimo/Tinos/Cousine/Noto fonts and glyph cache. |
| `HyperPresentation.Windowing` | Cross-platform window, render backend, frame pass and accessibility bridge contracts. |
| `HyperPresentation.Core` | Shared primitives: `LayoutRect`, input keys and pointers, `AccessibleNode` and native library loading. |
| `HyperPresentation.Platform.Linux` | Wayland and X11 windows with AT-SPI screen reader support (`LinuxPlatform.Open`). |
| `HyperPresentation.Platform.Windows` | Win32 windows with UI Automation screen reader support (`WindowsPlatform.Open`). |
| `HyperPresentation.Platform.MacOS` | Cocoa windows with NSAccessibility screen reader support (`MacOSPlatform.Open`). |
| `HyperPresentation.Platform.Browser` | A WebAssembly page's canvas as the window, on the Mono or CoreCLR runtime, with an ARIA mirror for screen readers (`BrowserPlatform.Open`). See [running in a browser](docs/browser.md). |
| `HyperPresentation.Rendering.Web` | WebGPU and WebGL 2 GPU render backends for the browser, written against the browser's own APIs. |
| `HyperPresentation.Platform.Media` | The media parts the platform packages share: hardware video decoders and sound output for `MediaPlayer` through HyperCodecs. The platform packages bring it in. |
| `HyperPresentation.Rendering.Vulkan` | Vulkan GPU render backend for Linux and Windows. |
| `HyperPresentation.Rendering.Direct3D` | Direct3D 11 GPU render backend for Windows. |
| `HyperPresentation.Rendering.Direct3D12` | Direct3D 12 GPU render backend for Windows. |
| `HyperPresentation.Rendering.Metal` | Metal GPU render backend for macOS. |
| `HyperPresentation.Rendering.Cpu` | Managed CPU render backend used everywhere when requested or when no GPU driver is available. |
| `HyperPresentation.Automation` | Drives an app from a test, in a window that shows on no screen (`UiPage.LaunchAsync`) or in a real window on the desktop (`UiPage.LaunchOnDesktopAsync`): finds controls by role, name, label or identifier, waits until each can be used, then clicks, types and reads. |

## Platform support

See [platform comparison](docs/platform-comparison.md) for how each HyperPresentation element maps to AppKit, WinUI, Qt and GTK.

| Capability | Linux | Windows | macOS |
| --- | --- | --- | --- |
| Window system | Wayland in a Wayland session; X11 without one, or when asked for | Win32 | Cocoa |
| GPU backends (try order) | Vulkan | Direct3D 11, Direct3D 12, Vulkan | Metal |
| CPU fallback | Automatic (`Rendering.Cpu`) | Automatic (`Rendering.Cpu`) | Automatic (`Rendering.Cpu`) |
| Screen reader bridge | AT-SPI (Orca) | UI Automation (Narrator, NVDA, JAWS) | NSAccessibility (VoiceOver) |
| System file chooser | XDG Desktop Portal | Windows Shell dialog | `NSOpenPanel` / `NSSavePanel` |
| Message dialog | Drawn dialog in desktop button order | Native Win32 message box | Native `NSAlert` |
| Colour chooser | Drawn swatch dialog | Native Windows colour dialog | Drawn swatch dialog |
| Shortcut modifier | `Control` (`Ctrl+S`) | `Control` (`Ctrl+S`) | `Command` mapped to `Control` (`⌘S`) |
| Move caret by word | `Control` + Arrows | `Control` + Arrows | `Option` + Arrows |
| Default dialog button | First on KDE, last on GNOME | First (left of Cancel) | Last (right of Cancel) |

The Windows platform layer and the Direct3D back ends need a 64 bit process (win-x64 or win-arm64): their native structures are laid out for 64 bit pointers, so a 32 bit process (win-x86) is refused with `PlatformNotSupportedException`. The Vulkan back end makes the same check: in a 32 bit process `VulkanContext.TryCreate` gives `null`, and the platform layer draws with the CPU back end.

## Quick start

### 1. Build a window with `UiApp` and JSON layouts

1. Add `HyperPresentation.App`, `HyperPresentation.Controls` and, in each head project, the platform package of its system:

   ```sh
   dotnet add package HyperPresentation.App
   dotnet add package HyperPresentation.Controls
   dotnet add package HyperPresentation.Platform.Linux
   dotnet add package HyperPresentation.Platform.Windows
   dotnet add package HyperPresentation.Platform.MacOS
   ```

   Each app head project references the one platform package of its system, and that reference alone decides the platform: each declares `HyperPresentation.Platform.PlatformHost` with the same members.

   The Windows and macOS platform packages are marked for their system, so their app head marks itself the same way, or the platform analyzer (CA1416) warns:

   ```csharp
   [assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")] // or "macos26.0"
   ```

   The packages target plain `net10.0` and `net11.0`; no macOS workload, Xcode or MAUI is needed. A Mac needs macOS 26 or later on Apple silicon: publish with `-r osx-arm64`, and an `osx-x64` build stops with error `HPMAC001`. AppKit answers only on the process's main thread, so open and run the window from `Main` before any `await`.

2. Add a `SettingsView.ui.json` file to your project (compiled to C# automatically at build time), then open and run it:

   ```csharp
   using var model = new SettingsViewModel();
   using var view = new SettingsView(); // generated from SettingsView.ui.json
   var options = new UiWindowOptions("Settings", 560, 520) { Media = PlatformHost.CreateMedia() };
   using var window = UiApp.Attach(PlatformHost.OpenWindow("my-app", RenderBackendPreference.Gpu, options.Logger), view.Content, options);
   using var bindings = view.Bind(model);
   window.Run();
   ```

3. Use `UiWindow` and dialog helpers while the app runs:

   | Task | Call |
   | --- | --- |
   | Switch theme or text size live | `window.Restyle(window.Options with { Palette = SoftPalettes.Dark, TextPoints = 12 })` |
   | Show a message box | `MessageDialogs.Show(window, new MessageRequest(title, text, MessageKind.Question, MessageButtons.YesNoCancel))` |
   | Pick files or folders | `window.Platform.PickPaths(request)` |
   | Pick a colour | `ColorDialogs.Show(window, title, initialColor)` |
   | Host inside your own `IPlatformWindow` | `UiWindow.Attach(platformWindow, rootElement, options)` |

See [`src/examples/HyperPresentation.Example`](src/examples/HyperPresentation.Example) for the complete Reading comfort example shown in the screenshots above. Its source is shared by one head project for each system (`src/examples/HyperPresentation.Example.Linux`, `.Windows` and `.MacOS`) and one for the browser (`.Browser`).

### 2. Open a low-level window and draw frames directly

Apps that render custom graphics can use the platform packages directly without `HyperPresentation.Controls`:

```csharp
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

const RenderBackendPreference Preference = RenderBackendPreference.Gpu;

// Each system's windows come from its own package; one build holds all three.
using var opened = OperatingSystem.IsMacOSVersionAtLeast(26) ? HyperPresentation.Platform.MacOS.MacOSPlatform.Open(Preference)
    : OperatingSystem.IsWindows() ? HyperPresentation.Platform.Windows.WindowsPlatform.Open(Preference)
    : HyperPresentation.Platform.Linux.LinuxPlatform.Open(Preference);

var window = opened.Window;
var running = true;

using var drawing = window.Exposed.SubscribeSafe(_ => Draw(window));
using var sizing = window.Resized.SubscribeSafe(_ => Draw(window));
using var closing = window.CloseRequested.SubscribeSafe(_ => running = false);
using var leaving = window.KeyDown
    .Where(static key => key.Key == Key.Escape)
    .SubscribeSafe(_ => window.AskToClose());

window.SetTitle("Hello HyperPresentation");
window.Show();
window.RequestFrame();

while (running)
{
    window.PumpEvents(100);
}

static void Draw(IPlatformWindow window)
{
    using var frame = window.Backend.BeginFrame();
    frame.Clear(0xFFEEF0FA);
    frame.FillRect(new LayoutRect(40, 40, 240, 140), 0xFF2F4F86);
}
```

| Core contract | Role in the frame loop |
| --- | --- |
| `IPlatformWindow` | Controls title, size, full-screen mode, cursor shape, clipboard and `PickPaths`. On Linux, `appId` matches your `.desktop` file name. |
| `window.Exposed`, `Resized`, `KeyDown`, `PointerMoved` and more | One `IObservable<T>` for each event, with its size, key or place. See [window events](docs/window-events.md). |
| `IFramePass` | Returned by `Backend.BeginFrame()`. Clears, fills rectangles, clips, fades layers and draws surfaces; disposing presents the frame. |
| `IRenderSurface` | Allocated from `Backend.Surfaces`. Upload premultiplied BGRA pixels once with `Write`; `DrawSurface` reuses the GPU texture on later frames. |
| `IAccessibilityBridge` | Attach your own `IAccessibleTree` with `opened.Accessibility.Attach(tree)` to publish roles, bounds, focus and text ranges to screen readers. |

## Controls and themes

`HyperPresentation.Controls` draws calm, predictable controls: compact and flat, with slightly rounded corners, no frame around a tool button until you point at it, a clear two-pixel accent focus ring that never shifts layout, and full-contrast text. Disabled controls fade in place without jumping.

### Colour palettes

| Soft Light (default) | Soft Dark |
| --- | --- |
| ![Soft Light control gallery](docs/images/controls-soft-light.png) | ![Soft Dark control gallery](docs/images/controls-soft-dark.png) |
| **KDE Breeze Light** | **KDE Breeze Dark** |
| ![Breeze Light control gallery](docs/images/controls-breeze-light.png) | ![Breeze Dark control gallery](docs/images/controls-breeze-dark.png) |

| Theme type | What it provides |
| --- | --- |
| `SoftPalettes.Light` / `SoftPalettes.Dark` | HyperPresentation's calm default light and dark colour schemes. |
| `BreezePalettes.Light` / `BreezePalettes.Dark` | KDE Plasma's Breeze colour schemes for matching a KDE desktop. |
| `KdeColorScheme.TryReadFile(...)` | Reads any KDE `.colors` file (such as `KdeColorScheme.UserGlobalsPath()`), filling missing roles from Breeze. |
| `ControlMetrics.For(scale, textPoints)` | Computes control heights, padding and spacing for the display scale and chosen text size so larger text scales every control cleanly. |

Apps can also switch palettes live on a running window:

| Light theme | Live switch to Dark colours |
| --- | --- |
| ![The window in light colours](docs/images/window-light.png) | ![The same window in dark colours](docs/images/window-dark.png) |

### Interactive views, menus and dialogs

| Trees and sortable tables | Calendars and date pickers |
| --- | --- |
| ![A split view with a tree beside a sortable table](docs/images/data-views.png) | ![A calendar, and a date picker with its calendar open](docs/images/pickers.png) |
| **Menu bars and cascading submenus** | **Modal dialogs over dimmed windows** |
| ![MenuBar with File menu and Export submenu](docs/images/menus.png) | ![Modal Rename dialog over a dimmed window](docs/images/dialog.png) |

## All 80 layout elements

Every element below works both in C# (`HyperPresentation.Controls.Elements`) and in `*.ui.json` files. Full property and signal tables are generated directly from the code in [layout elements](docs/layout-elements.md). To build your own from these, see [your own controls](docs/custom-controls.md), and to build them in code, see [fluent builders](docs/fluent-builders.md).

### Layout and containers

| Element | What it does |
| --- | --- |
| `Column` | Stacks children vertically from top to bottom. |
| `Row` | Places children horizontally from start to end. |
| `Grid` | Aligns children in fixed-column rows (ideal for label-and-field forms); the last column takes spare width. |
| `Group` | Wraps controls inside a titled frame. |
| `Card` | Groups related details inside a softly raised surface box. |
| `ScrollView` | Scrolls content with the mouse wheel or scroll bar, skips off-screen drawing, and keeps focused controls in view. |
| `SplitView` | Places two panes side by side (or stacked) with a divider resized by pointer drag or arrow keys. `fixedPane` keeps one pane, such as a sidebar, at its size as the window grows, and `fixedPaneSize` gives and reads that size. |
| `Expander` | Shows or hides child controls under a collapsible disclosure heading. |
| `Accordion` | Stacks `Expander` sections so opening one automatically closes the previous one. |
| `Spacer` | Absorbs spare space along a `Row` or `Column` to push following elements to the far edge. |
| `Separator` | Draws a subtle dividing line across a `Column` or down a `Row`. |
| `DockPanel` | Docks children to its edges in order, as a window docks its toolbar, status bar and side panes; the rest share what remains. |
| `WrapPanel` | Places children left to right and starts a new row when the next one does not fit, for chips, tags and thumbnails. |
| `Carousel` | Shows one child at a time with arrows and a dot for each child under it; Left and Right move through the children. |

### Commands, bars, navigation and dialogs

| Element | What it does |
| --- | --- |
| `Button` | Standard push button with label, optional glyph, and `isDefault` support for `Enter`. |
| `ToolButton` | Flat toolbar button with glyph, text or toggle state. |
| `MenuButton` | Opens a dropdown menu of `MenuItem` children, or acts as a split button with a primary click action plus menu arrow. |
| `ToolBar` | Header-styled command strip along the top of a window. |
| `StatusBar` | Compact status strip along the bottom of a window. |
| `TabView` | Displays one `TabPage` at a time under a tab strip while keeping a stable size across pages. |
| `TabPage` | Named page inside a `TabView`, with optional close button and `CloseRequested` signal. |
| `Breadcrumb` | Interactive path trail (`Library > Guides > Comfort`) navigated by click or Left/Right/Enter keys. |
| `MenuBar` | Top-level window menu bar opened by click, `F10` or `Alt`, with window-wide item shortcuts. |
| `Menu` | Standalone popup or context menu shown at any position via `host.ShowMenu(menu, x, y)`. |
| `MenuItem` | Menu action, submenu parent, section heading, checkable toggle, or dot-marked radio choice group. |
| `Dialog` | Modal dialog shown via `host.ShowDialog(dialog)` over a dimmed backdrop that traps focus until closed. |
| `DialogButtons` | Equal-width dialog action row that orders the default button automatically for Windows, macOS, KDE or GNOME. |
| `NavigationView` | Chooses pages from a list down the side, as a settings window does; the chosen page fills the room beside the list. |
| `Pager` | Moves through numbered pages of results with previous and next arrows and gaps marked between the pages. |
| `StepIndicator` | Shows where the user is in a task of several steps, with the steps done ticked and a line joining them. |

### Text, inputs, choices and pickers

| Element | What it does |
| --- | --- |
| `Label` | Displays `body`, `hint`, `heading`, `title` or `error` text. |
| `Link` | Underlined interactive link activated by click, `Space` or `Enter`. |
| `Icon` | Standalone vector glyph at standard or double icon size. |
| `Badge` | Pill indicator for counts or short tags (`4 files`, `New`) tinted by `information`, `success`, `warning` or `error`. |
| `TextField` | Single-line, `password`, `search` (with clear button) or `multiLine` editor with clipboard, word-jump, suggestions and validation states. A mask, a length limit counted in text elements, upper or lower case, named or listed allowed characters, and an edit handler that can accept, refuse or rewrite any typed, pasted or coded edit; a refusal is announced to screen readers once per run. See [Text field input rules](docs/layouts.md#text-field-input-rules). |
| `NumberBox` | Numeric field with increment/decrement steppers, range clamping, arrow/page-key stepping and typed input. |
| `CheckBox` | Two-state or three-state (`Mixed`) check option. |
| `Switch` | Sliding on/off toggle for settings that take effect immediately. |
| `RadioButton` | Single choice within a shared panel and group name. |
| `RadioGroup` | Column of radio choices bound cleanly through a single `SelectedIndex`. |
| `SegmentedControl` | Joined button strip for picking one mode out of a small set (`Tight`, `Normal`, `Roomy`). |
| `ComboBox` | Dropdown selector opened by click, `Space` or arrow keys. |
| `Slider` | Horizontal or vertical value track with optional step ticks. |
| `CalendarView` | Month grid starting on the culture's first weekday, navigated by arrows and `PageUp`/`PageDown`. Can choose a run of days (`Shift` with an arrow, `PageUp`/`PageDown`, `Home` or `End` previews it, `Enter` ends it, and `rangeChanged` signals it), mark days and block days. Screen readers get a node for each day with its date, chosen state, disabled state for blocked days, and a "marked" note. |
| `DatePicker` | Compact date field that opens a popup `CalendarView` below itself; can take a run of days, shown as "start to end" (`ChooseRange` sets one from code and `rangeChanged` signals it). |
| `TimePicker` | Culture-aware 12-hour or 24-hour time input with keyboard and button stepping. |
| `ColorEditor` | Full colour editor: a square or colour wheel, a bar, optional alpha, a swatch and a hex field, in HSV (HSB), HSL or RGB. |
| `ColorPicker` | Keyboard-navigable grid of named colour swatches (12 calm defaults or custom app palettes), with an optional custom swatch that opens a `ColorEditor`. |
| `Avatar` | Shows a person as a circle: their picture, or their initials on a colour picked from their name. |
| `Tag` | Short word in a rounded box that can be checkable like a check box, or removable with a cross. |
| `RichLabel` | Wrapping paragraph with strong text, `code` and links; a link signals its target through `LinkActivated`. |
| `ItemSpinner` | Steps through a short ordered list of choices with up and down arrows. |
| `Rating` | Score out of a few stars chosen by click or arrow keys; choosing the current score again clears it. |
| `RangeSlider` | Span chosen along a groove with two handles, such as a page range or a price filter. |
| `ShortcutField` | Records a keyboard shortcut from the next key and modifiers pressed, written as the platform writes shortcuts. |
| `KeyBindingEditor` | Lists every action of a `KeyBindingRegistry` under category headings, so a person can search, change, reset and undo keys, with a plain-words message and one button when keys clash. See [key bindings](docs/key-bindings.md). |

### Data views, documents and feedback

| Element | What it does |
| --- | --- |
| `ListView` | Virtualised single-column list; 100,000 rows cost the same frame time as 10. |
| `TreeView` | Virtualised hierarchical tree expanded and collapsed with pointer or Left/Right/Enter keys. |
| `Table` | Virtualised multi-column table with click-to-sort headers and draggable column dividers. |
| `TileView` | Virtualised responsive grid of thumbnails or icons that releases off-screen surfaces automatically, with optional check boxes so several tiles can be chosen. |
| `SheetView` | Multi-threaded tiled document and page viewer with smooth zoom, pan, spreads and overlays. |
| `ImageView` | Aspect-preserving still image or video view backed by a render surface. Never stretches past 1:1 pixels. |
| `BlockList` | Virtualised list of paragraphs and headings of any length, loaded in groups from an async source, with typography, dimming of non-current blocks, highlighted runs, keyboard navigation and screen reader list positions. |
| `MediaBar` | Play, pause and seek bar for a video, with the time as "1:23 of 4:56". It plays nothing itself: the app sets `Position`, `Duration` and `IsPlaying` and answers `PlayToggled` and `PositionChanged`. |
| `MediaPlayer` | Plays a video or sound file with its own picture area, sound and `MediaBar`. Decodes on a worker through HyperCodecs, with an `Acceleration` of `Auto`, `Gpu` or `Cpu` and a fall back when the GPU is not available. |
| `Canvas` | Focusable custom-drawn box (`ICanvasContent`) with pointer capture, cursor shapes and screen reader role/label. |
| `PropertyGrid` | Lists the properties of your object under headings, with an editor beside each name, and writes edits to it. Uses the standard .NET attributes and takes your own editors. See [show an object's settings](docs/property-grid.md). |
| `InkPad` | Box the user draws in with a mouse, pen or finger, such as a pad for a signature. |
| `Chart` | Line, area or bar chart of one or more series with grid lines, labels and a title; drawn once per data change, cut to the pixels it has, with arrow-key and pointer reading of each value and a text summary for screen readers. |
| `Sparkline` | Tiny line, area or bar chart one text line high with no axes, with a spoken summary such as "12 to 30, rising". |
| `Shape` | Rectangle, rounded rectangle, ellipse or line in colours from the look, for decoration or, with a description, meaning. |
| `ScrollBar` | Stand-alone scroll bar for content the app moves itself. |
| `Skeleton` | Still grey shapes where content will be while it loads; a screen reader hears that the content is loading. |
| `ProgressBar` | Determinate or indeterminate linear progress bar. |
| `ProgressRing` | Compact circular dot ring that fills clockwise from `0` to `1`. |
| `BusyIndicator` | Spinning ring for work of unknown duration (pauses motion automatically when reduced motion is active). |
| `Meter` | Quantity gauge (such as disk or cache usage) that shifts from green to amber (`Warning`) and red (`Critical`). |
| `InfoBar` | Dismissible banner tinted with a leading accent stripe for `information`, `success`, `warning` or `error` notices. |
| `EmptyState` | Centred glyph, heading and help line for views with no items yet. |
| `Popover` | Lightweight popup panel anchored under a button via `host.ShowPopover(popover, anchor)`. |

- **Command bars:** Set `wrap: true` in a JSON `ToolBar` or `MenuBar` to keep commands on screen as the bar narrows. Let the bar take its measured height so it has room for extra rows. Bind a `ToolButton`'s `icon` to an app-owned `IToolIcon`, and set `showText: false` to hide the label without changing its accessible name. Use `accessibleName` to name icon-only commands that have no text.
- **Long text:** `BlockList` shows paragraphs and headings of any length from an async `IBlockSource`, loading only the groups near the screen. Set its typeface, size, line and paragraph spacing, line width and colours, dim the blocks that are not current, mark runs of text and the sentence and word being read, follow a source that grows or changes, and bind the current and first visible blocks. `RichLabel` takes the same typography. See [layouts](docs/layouts.md#long-text).
- **Icons from files:** Declare named icons in a layout's `icons` member, each from an SVG, a PNG or any picture the codecs decode. The build bakes each one for the end point's graphics back ends and embeds it in the assembly, so nothing converts a picture at run time, and a missing or undecodable file fails the build. Controls show one with `iconName`. See [layouts](docs/layouts.md#icons).
- **App icons:** Name one picture in [`app.ui.json`](docs/app-description.md) and the build makes the Windows, macOS and Linux icons. See [app icons](docs/app-icons.md).
- **One running app:** `SingleInstance` hands a second launch's files and links to the running app. See [app lifecycle](docs/app-lifecycle.md).
- **Window and system signals:** the generated app class tells of the window being hidden, display changes, theme, contrast, motion, text size, language, power saving, sleep and log out. See [app lifecycle](docs/app-lifecycle.md#the-window-and-the-system).
- **Animation:** A `Storyboard` fades, slides and resizes elements, from a layout's `storyboards` or from C#. It goes straight to the end for people who want less motion. See [animation](docs/animation.md).
- **Saved state:** `AppFolders`, `AppStateFile`, `WindowPlacement` and `RecentFiles` keep settings, window size and recent files in each system's standard folders. See [saved app state](docs/app-state.md).
- **Popup menus:** Set `window.Host.OpenMenusOnHover = false` to make clicks and keys open menus and replace the list when entering a submenu. Choose **Back** or press Left or Escape to return. Long menus fit inside the window and scroll with the wheel and arrow keys in either mode.
- **Previews and notes:** Set `LeavesPointer` on a `Popover` (`"leavesPointer": true` in a layout) and show it with `ShowPopover`. It takes no pointer or keyboard, so the tab or text under the pointer stays hovered and nothing flickers. Escape, a press or `ClosePopover` closes it.
- **Document tabs:** Set `TabStripTrailingSpace` to leave room for window controls. `TabView` reveals the header on selection, and the wheel pans the strip without changing selection. Follow `HoveredTabChanged` (`hoveredTabChanged` in a layout) to show a tab preview: it gives the page, index and header bounds under the pointer, and `TabHover.None` when there is none. Set `CanReorderTabs` to receive `ReorderRequested` on drop; call `MoveTab` only when the app accepts the move.
- **Scrollbar contrast:** Set `UiWindowOptions.ScrollBars` (or `ControlLook.ScrollBars` for a custom host) to keep the track visible at rest or override the thumb and track colors. The setting applies to both axes of every overflowing control that uses the shared scrollbar painter.

For content too large to lay out at once, call `canvas.SetScrollExtent(new(width, height))` with the full size in device pixels at the current zoom. The canvas keeps its normal layout size and adds bars where the content overflows. In `ICanvasContent.Paint`, use `canvas.Scroll.X` and `.Y` as the content origin visible at `frame.Bounds`' top-left corner, and draw just the tiles that intersect `frame.Clip`.

Call `canvas.ScrollTo(x, y)` for navigation, and subscribe to `canvas.ScrollChanged` for changes to the offset, extent or viewport. Use these APIs on the UI thread. Scroll offsets clamp when the viewport or zoomed extent changes. The content has first refusal on wheel and keyboard input; unhandled arrows, page keys, Home, End and wheel input scroll the canvas. Shift+wheel or a sideways wheel scrolls across. Press a bar's track to move by one viewport, or drag its thumb. You can also use these APIs on a named `Canvas` from a JSON layout.

Set `canvas.AccessibleContent` to an app-owned `IAccessibleTree` to publish its root below the canvas. Use device pixels relative to the canvas viewport for node bounds and hit tests. HyperPresentation maps IDs separately for each canvas and routes focus, actions, text and caret requests to the right source. Set the property to `null` on the UI thread to detach a document; the canvas does not dispose the source.

### Images and video

Set `ImageView.Image` to the output of `ImagePixels.LoadAsync(path, cancellationToken)` or `ImagePixels.Decode(bytes, cancellationToken)`. These methods use the HyperCodecs 2.0 format registry, not a list of extensions maintained by HyperPresentation. For SVG and SVGZ, use `LoadSvgAsync` or `RenderSvg` with the viewport size. `DecodeFrame` selects a composited GIF, APNG or WebP frame. Use `SaveAsync` with an extension that HyperCodecs can encode.

To play a local video, attach an `ImageView` to a `UiWindow` and call `window.PlayVideoAsync(view, path, cancellationToken)` from the window thread. Keep pumping the window while playback runs and observe the returned task for errors. HyperCodecs opens the file and decodes the first supported video track on a worker. Cancelling leaves the latest picture on screen. Closing the window or assigning a still image stops playback and releases it. This API plays the picture only, without audio; use `MediaPlayer` for sound.

`MediaPlayer` plays a video or sound file with its own picture area, sound and `MediaBar`. Set `Source` to a path, or call `Load(stream)`, and use `Play`, `Pause`, `Seek`, `Volume`, `Muted`, `Loop` and `AutoPlay`. It signals `PlayToggled`, `PositionChanged`, `Ended` and `Failed`, and reports `IsBuffering`, `Position` and `Duration`. Space plays or pauses, Left and Right seek, Home and End go to the ends, Up and Down change the volume, M mutes and F takes the window full screen. Screen readers hear the state ("Playing", "Paused", "Loading", "Ended") when it changes, never the time. With reduce motion on, `AutoPlay` shows the first picture and waits for play. The sound clock drives the picture when the file has sound, and a steady clock drives a silent file; pictures that arrive late are dropped.

Set `UiWindowOptions.Media` to `PlatformHost.CreateMedia()`, as the generated app class does, to get the system's hardware video decoders and sound output through HyperCodecs. In a browser it gives the managed decoders and the page's sound. Without one, `MediaPlayer` uses the managed decoders on the CPU and plays no sound.

`Acceleration` chooses where pictures are decoded and shown:

| Value | Behaviour |
| --- | --- |
| `Auto` (default) | Takes the platform's own choice of decoder and the window's render backend. It runs on the GPU only when the decoder is a hardware one and the window draws through a GPU backend (Vulkan, Direct3D or Metal); otherwise it runs on the CPU. |
| `Gpu` | Asks for the hardware decoder and the GPU present path. Pictures decode ahead on a worker into a ring of reusable buffers, and each is uploaded once with no allocation. |
| `Cpu` | Uses the managed decoder and the CPU present path. |

Nothing refuses to play. When `Gpu` is not possible, the player falls back to `Cpu`. `ActiveAcceleration` says which is in use, `AccelerationReason` says why in plain words when it is not the one asked for, and `AccelerationChanged` signals a change. What `Auto` picks on each system:

| System | Hardware decoder | Sound output |
| --- | --- | --- |
| Linux | VA-API (H.264 and H.265) for large pictures; the managed decoder first for small ones | PulseAudio or PipeWire |
| Windows | Media Foundation, only for an app that targets a Windows platform framework such as `net11.0-windows10.0.19041` | WASAPI, with the same condition |
| macOS | None yet: the managed decoders run | None yet |

Windows and macOS behaviour is proven only by CI.

### Host overlays, keyboard navigation and painters

When hosting an element tree directly in an `IPlatformWindow` (without `UiApp`), `ElementHost` manages layout, input, overlays and screen reader updates:

```csharp
var host = ElementHost.Attach(form, look);
host.Resize(new LayoutRect(0, 0, width, height));
using var redraw = host.Invalidated.SubscribeSafe(_ => window.RequestFrame());
using var keys = window.KeyDown.SubscribeSafe(key => ElementInput.KeyDown(host, key));
using var pressed = window.PointerDown.SubscribeSafe(pointer => ElementInput.PointerDown(host, pointer));
using var readers = ElementAccessibility.Attach(host);
opened.Accessibility.Attach(readers);

// Inside your Exposed frame pass:
ElementPainter.Paint(frame, host);
```

Pass on each kind of input the controls need. The [window events guide](docs/window-events.md#controls-in-a-window-of-your-own) lists them all.

| Feature | How it works |
| --- | --- |
| Overlays | `host.ShowMenu(menu, x, y)`, `host.ShowPopover(popover, button)`, `host.ShowDialog(dialog)` and `host.ShowToast(text, kind)` (spoken to screen readers) and `host.ShowToast(text, kind, actionText)`, which adds an action such as "Undo" and returns a signal for each press. F6 moves the keyboard to the action, and the toast stays while the pointer or keyboard is on it. |
| Keyboard flow | `Tab` / `Shift+Tab` walk controls in reading order, `Space` toggles, `Enter` triggers the default button, `F10` opens `MenuBar`, `Ctrl+Tab` switches tabs, and `Escape` closes popups. |
| Echo-free signals | Observable signals (`Button.Clicked`, `TextField.TextChanged`, `CheckBox.CheckedChanged`) fire only on user actions, never when code sets a property. |
| Direct painters | Static painters (`ButtonPainter`, `CheckPainter`, `TextFieldPainter`, `MenuPainter`, `SurfacePainter`) let custom views draw individual themed controls using `ShapeCache` and `FontTextPainter`. |

## Document sheets and text rendering

### Tiled `SheetView` for pages and large images

`SheetView` handles scrolling, zooming (`Ctrl` + wheel or keys around the focal point), fit-to-width or fit-to-page layout, two-page spreads and background tile rendering with zero allocations during steady scrolling:

```csharp
using var renderer = new SheetRenderer(window.Platform.Backend.Surfaces);
var pages = new SheetView { Source = document, Renderer = renderer, Fit = SheetFit.Width, Grow = 1 };
using var turned = pages.CurrentSheetChanged.SubscribeSafe(page => status.Text = $"Page {page + 1}");
```

| Type | Responsibility |
| --- | --- |
| `ISheetSource` | Implemented by the app to report sheet count, sheet sizes, and render a requested pixel tile on a background thread. |
| `ISheetOverlay` | Optional layer that takes keys and the pointer over sheets before the view does, and can draw in sheet coordinates. |
| `SheetMark` | Something marked on a sheet in the theme's colours: a match, a shape, resize grips, a caret, a label, a text, a picture or the line being read. |
| `SheetGoal`, `SheetSpot` | A place for the view to go to, and the place it is at, so an app can show a match or go back to where someone stopped. |
| `SheetRotation` | Turns every sheet a quarter or half way round. Points and marks stay in the units of the sheet as its source has it. |
| `SheetTurn` | How one sheet takes the place of the next while `IsPaged` shows one at a time. |
| `SheetRenderer` | Shared worker pool and tile cache across all `SheetView` instances in the application. Call `Forget(id, sheet)` when what is on a sheet changes, or `Forget(id)` when sheets are added, removed or resized, or the source closes. Every view showing it draws again. |
| `ElementSheets` | Helpers to scroll a point into view (`Reveal`) and convert coordinates between the window and a sheet (`PointAt`, `PlaceOf`). |

### Self-contained text (`HyperPresentation.Text`)

- **No native font dependencies:** Reads TrueType (`.ttf`) and OpenType/CFF (`.otf`) tables directly in managed C#.
- **Bundled and fallback faces:** Ships Arimo (sans), Tinos (serif), Cousine (monospace) and Noto script faces, falling back to system fonts for CJK and additional scripts.
- **OpenType shaping:** Shapes ligatures, kerning, marks and complex scripts cleanly.
- **Cached glyph runs:** `FontTextPainter` rasterises anti-aliased runs into backend surfaces once and reuses them across frames with zero allocations. A host that draws its own frames calls `Trim()` on the `FontTextPainter` and the `ShapeCache` after each presented frame, which lets go of runs and tiles no recent frame used and never of one the frame just placed. `UiWindow` does this for you.
- **App-drawn outlines:** Reuse an `OutlineRasterizer` to write closed `OutlineEdge` contours as coverage masks or premultiplied BGRA pixels in an existing surface. Coordinates are in surface pixels, with y increasing downward. Reverse the winding of holes; pass a straight-alpha ARGB color when drawing a surface.

## Declarative JSON layouts (`*.ui.json`)

Every `*.ui.json` file in a project referencing `HyperPresentation.Controls` is compiled into a partial C# class at build time. Point `$schema` at [`hyperpresentation-layout.schema.json`](src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json) (also packed inside the NuGet package's `schema` folder) for editor autocompletion.

The generator reads each element's properties, signals and children from the control's own C# type, not from a list. A layout can set every public settable property of every element (colours, sizes, text, enums, flags, key chords, records) and bind it to a view model property; add a property to a control, or a new control, and layouts can use it with no generator change. Mark a property `[Color]` to take colours, or `[LayoutIgnore]` to keep it out. A mistyped member is an error that lists the members the element has. A layout's `theme` member picks a built-in theme (`light`, `dark`, `highContrast`, `highContrastDark` or `system`); see [layouts](docs/layouts.md#themes).

```jsonc
{
  "class": "MyApp.Views.SettingsView",
  "viewModel": "MyApp.ViewModels.SettingsViewModel",
  "root": {
    "type": "Column",
    "padding": 10,
    "children": [
      { "type": "Label", "kind": "heading", "text": "Reading" },
      { "type": "CheckBox", "name": "darkMode", "text": "Dark mode", "isChecked": { "bind": "DarkMode", "mode": "twoWay" } },
      { "type": "Slider", "minimum": 8, "maximum": 28, "value": { "bind": "TextSize", "mode": "twoWay" } },
      { "type": "Button", "text": "Save", "isDefault": true, "clicked": "Save", "isEnabled": { "bind": "CanSave" } },
      { "type": "Button", "text": "Cancel", "isEnabled": { "bind": "Busy", "invert": true } }
    ]
  }
}
```

### Bindings, signals and generated hooks

| Feature | Syntax / Member | Behaviour |
| --- | --- | --- |
| One-way binding | `{ "bind": "CanSave" }` | Follows an `IObservable<T>` onto the UI thread (or reads a plain member once with `HUI015` warning unless `"mode": "oneTime"`). |
| Two-way binding | `{ "bind": "DarkMode", "mode": "twoWay" }` | Follows the view model and writes user changes back to an `IObserver<T>` / `Signal<T>` or settable property. |
| Boolean invert | `{ "bind": "Busy", "invert": true }` | Negates a `bool` value in both directions. |
| Signal wiring | `"clicked": "Save"` | Calls a parameterless or single-value method on the view model, or forwards to `{ "bind": "ObserverMember" }`. |
| Generated `Content` | `view.Content` | Builds and returns the root element on first access. |
| Named elements | `"name": "darkMode"` | Generates a strongly typed `DarkMode` property on the view class. |
| `Bind(viewModel)` | `using var sub = view.Bind(model);` | Connects all bindings and signals, returning one `IDisposable` (`HUI100` warns if ignored). |
| Partial hooks | `OnBuilt(root)` / `OnBound(vm, bindings)` | Optional partial methods emitted only when declared in your hand-written partial class. |
| Custom two-way | a signal named `<Property>Changed` | Makes a property on your own element two-way bindable in JSON layouts. See `docs/layouts.md` for the names. |

### Build-time layout diagnostics

Layout mistakes fail the build with the exact line and column in the `.ui.json` file. `LayoutAnalyzer` reports them, so they also show in the editor as you type. The source generator reports nothing itself: for a layout with an error it only declares the class. See [layouts](docs/layouts.md) for the complete specification.

| Rules | What is checked |
| --- | --- |
| `HUI001`, `HUI002`, `HUI018`, `HUI019` | Valid JSON syntax, valid `class` name, required `root` element, and no duplicate layouts for one class. |
| `HUI003`, `HUI013`, `HUI017` | Known concrete element type with a parameterless constructor, and `children` only on panel types. |
| `HUI004`, `HUI005`, `HUI016` | Known writable property or signal, compatible literal value (ISO date, `#RRGGBB` colour, number), and valid enum member. |
| `HUI006`, `HUI007` | Unique element `name` values that are valid C# property identifiers. |
| `HUI008` - `HUI012`, `HUI014` | Resolvable `viewModel` type and member, compatible binding types, valid `twoWay` targets, and valid signal methods. |
| `HUI015`, `HUI021`, `HUI100` | Warnings for non-observable one-way bindings, unknown top-level keys, and undisposed `Bind(...)` return values. |
| `HUI029` - `HUI031` | Values inside their declared limits, members written once, and values that do not contradict each other. |
| `HUI034`, `HUI035`, `HUI107`, `HUI108` | A ReactiveUI command given a value of another type, or none when it needs one. |
| `HUI101`, `HUI102` | C# constants inside declared limits, and no element added to a second place in a tree. |
| `HUI033`, `HUI103` | A value that could not be checked against its `RegularExpression` pattern, and why. |
| `HUI104` | A `RegularExpression` pattern to be compiled ahead that is not supported. |
| `HUI105`, `HUI106` | A control declared in a layout with a wrong `control` member, or one that holds itself. |
| `HUI200` to `HUI208` | Something wrong in [`app.ui.json`](docs/app-description.md). |

## Environment variables

Users and developers can override windowing and rendering settings without rebuilding:

| Environment variable | Values / Example | Effect |
| --- | --- | --- |
| `HYPERPRESENTATION_RENDER_BACKEND` | `gpu`, `auto`, `cpu`, `d3d11`, `d3d12`, `vulkan` | Forces a render backend (still falls back to `cpu` if unavailable). |
| `HYPERPRESENTATION_SCALE` | `1.5`, `2.0` | Overrides the detected display scale factor. |
| `HYPERPRESENTATION_OWN_WINDOW_FRAME` | `1` / `true` | Skips server-side Wayland title bars so the app draws its own frame. |

### Linux render back ends

Linux has two render back ends: Vulkan, and the managed CPU one. Vulkan is tried first. A window falls back to the CPU back end when:

- the machine has no Vulkan loader, no Vulkan driver, or no GPU with a graphics queue;
- on Wayland, the compositor does not accept dmabufs (it has no `zwp_linux_dmabuf_v1`), or the GPU cannot export them;
- on X11, there is no X server connection or no GPU that can present to the window.

`HYPERPRESENTATION_RENDER_BACKEND` overrides the app's preference. `cpu` always uses the CPU back end. `vulkan` and `gpu` ask for Vulkan and still fall back when the checks above fail.

## Building and testing from source

Install the .NET 11 SDK (plus the .NET 10 runtime to run tests on both `net10.0` and `net11.0`):

```sh
cd src
dotnet build HyperPresentation.slnx -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Core.Tests/HyperPresentation.Core.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Windowing.Tests/HyperPresentation.Windowing.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Controls.Tests/HyperPresentation.Controls.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Controls.Analyzers.Tests/HyperPresentation.Controls.Analyzers.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Controls.Generator.Tests/HyperPresentation.Controls.Generator.Tests.csproj" -v q --nologo
dotnet pack HyperPresentation.slnx -c Release -o ../artifacts/packages -v q --nologo
```

Each system's tests and benchmarks have their own projects, named for it (`*.Linux.Tests`, `*.Windows.Tests`, `*.MacOS.Tests`). They run on that system.

### Repository layout

| Folder | Contents |
| --- | --- |
| `src/HyperPresentation.*` | Shipped runtime libraries (`Core`, `Windowing`, `Text`, `Controls`, `App`, `Platform.*`, `Rendering.*`). |
| `src/HyperPresentation.Controls.Generator` | Incremental Roslyn source generators for `*.ui.json` layouts, elements and observables. |
| `src/HyperPresentation.Controls.Analyzers` | Roslyn analyzers that check layouts, `app.ui.json` and the C# that uses the controls. |
| `src/HyperPresentation.Controls.Generator.Shared` | The layout reading code both are built from. |
| `src/examples/HyperPresentation.Example*` | The Reading comfort sample app: shared source and one head for each system. |
| `src/tests` | Headless unit, rendering, accessibility and generator test suites. |
| `src/benchmarks` | BenchmarkDotNet suites and `allocations-explained.json` baseline. |
| `src/tools` | EventPipe allocation and CPU audit scripts plus the Direct3D shader compiler ([tools guide](src/tools/README.md)). |
| `docs` | [Layout format](docs/layouts.md), [generated element reference](docs/layout-elements.md), [platform comparison](docs/platform-comparison.md) and screenshots. |
| `icons` | HyperPresentation package and application icons. |

## Contributing and licence

Contributions, bug reports and feature requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request, and report security issues privately through [SECURITY.md](SECURITY.md).

Released under the MIT Licence. See [LICENSE](LICENSE).
