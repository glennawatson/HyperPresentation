<p align="center">
  <img src="icons/HyperPresentation-512.png" alt="HyperPresentation logo" width="160" />
</p>

# HyperPresentation

HyperPresentation is a fast, toolkit-free UI framework for .NET on Linux, Windows and macOS. It opens native windows, renders with the GPU or a managed CPU fallback, handles keyboard and pointer input, and publishes your UI to native screen readers with no XAML, no GTK, no Qt and no reflection.

Use the low-level windowing layer to draw your own pixels, or add `HyperPresentation.Controls` and `HyperPresentation.App` for 55 calm, accessible controls and `*.ui.json` views compiled to C# at build time for trimming and Native AOT.

| Linux (X11 and Wayland) | Windows 11 (Win32) | macOS (Cocoa) |
| --- | --- | --- |
| ![Reading comfort example on Linux](docs/images/linux.png) | ![Reading comfort example on Windows 11](docs/images/windows.png) | ![Reading comfort example on macOS](docs/images/macos.png) |
| Native frame, Cancel before Save on GNOME | Win32 frame, Save before Cancel | Cocoa frame, Cancel before Save |

## Why HyperPresentation

- **Native everywhere:** Wayland and X11 on Linux, Win32 on Windows, and Cocoa on macOS.
- **GPU first, CPU ready:** Vulkan, Direct3D 11, Direct3D 12 and Metal, with automatic fallback to a managed CPU renderer.
- **Built-in accessibility:** One `IAccessibleTree` drives AT-SPI (Orca), UI Automation (Narrator, NVDA, JAWS) and NSAccessibility (VoiceOver).
- **Calm, adjustable controls:** Rounded frames, clear focus rings, high-contrast text, live dark mode and scalable text metrics.
- **Compile-time JSON layouts:** A Roslyn source generator turns `*.ui.json` files into strongly typed C# views with zero runtime parsing.
- **Zero-allocation hot paths:** Trim and Native AOT safe, targeting `net10.0` and `net11.0`, with zero allocations on steady frames.

## How the framework fits together

Pick the level your application needs. Every upper layer builds cleanly on the contracts below it.

```mermaid
flowchart TB
    App["HyperPresentation.App (UiApp, UiWindow, native dialogs)"]
    Controls["HyperPresentation.Controls (55 elements, palettes, *.ui.json generator)"]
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
| `HyperPresentation.App` | Open a native window and run an element tree or JSON layout in one call (`UiApp.Open`). |
| `HyperPresentation.Controls` | Build forms, menus, tables, trees, dialogs and paged `SheetView` views in code or `*.ui.json`. |
| `HyperPresentation.Text` | Measure, shape and draw crisp cached text without native font libraries. |
| `HyperPresentation.Windowing` | Own the frame loop yourself over `IPlatformWindow`, `IFramePass` and `IAccessibilityBridge`. |
| `HyperPresentation.Core` | Share geometry, input types, pixel surfaces and accessibility nodes across libraries. |

## Packages

An application normally installs `HyperPresentation.App` (or `HyperPresentation.Controls`) together with the platform packages for the operating systems it ships on. Each platform package brings in its render backends automatically.

| Package | Purpose |
| --- | --- |
| `HyperPresentation.App` | One-call application host (`UiApp`, `UiWindow`) plus native message, file and colour dialogs. |
| `HyperPresentation.Controls` | 55 UI elements, Soft and KDE Breeze palettes, painters, and the `*.ui.json` C# source generator. |
| `HyperPresentation.Text` | Managed TrueType/OpenType parser, script shaper, bundled Arimo/Tinos/Cousine/Noto fonts and glyph cache. |
| `HyperPresentation.Windowing` | Cross-platform window, render backend, frame pass and accessibility bridge contracts. |
| `HyperPresentation.Core` | Shared primitives: `LayoutRect`, input keys and pointers, `AccessibleNode` and native library loading. |
| `HyperPresentation.Platform.Linux` | Wayland and X11 windows with AT-SPI screen reader support (`LinuxPlatform.Open`). |
| `HyperPresentation.Platform.Windows` | Win32 windows with UI Automation screen reader support (`WindowsPlatform.Open`). |
| `HyperPresentation.Platform.MacOS` | Cocoa windows with NSAccessibility screen reader support (`MacOSPlatform.Open`). |
| `HyperPresentation.Rendering.Vulkan` | Vulkan GPU render backend for Linux and Windows. |
| `HyperPresentation.Rendering.Direct3D` | Direct3D 11 GPU render backend for Windows. |
| `HyperPresentation.Rendering.Direct3D12` | Direct3D 12 GPU render backend for Windows. |
| `HyperPresentation.Rendering.Metal` | Metal GPU render backend for macOS. |
| `HyperPresentation.Rendering.Cpu` | Managed CPU render backend used everywhere when requested or when no GPU driver is available. |

## Platform support

See [platform comparison](docs/platform-comparison.md) for how each HyperPresentation element maps to AppKit, WinUI, Qt and GTK.

| Capability | Linux | Windows | macOS |
| --- | --- | --- | --- |
| Window system | Wayland, then X11 (including XWayland) | Win32 | Cocoa |
| GPU backends (try order) | Vulkan | Direct3D 11, Direct3D 12, Vulkan | Metal |
| CPU fallback | Automatic (`Rendering.Cpu`) | Automatic (`Rendering.Cpu`) | Automatic (`Rendering.Cpu`) |
| Screen reader bridge | AT-SPI (Orca) | UI Automation (Narrator, NVDA, JAWS) | NSAccessibility (VoiceOver) |
| System file chooser | XDG Desktop Portal | Windows Shell dialog | `NSOpenPanel` / `NSSavePanel` |
| Message dialog | Drawn dialog in desktop button order | Native Win32 message box | Native `NSAlert` |
| Colour chooser | Drawn swatch dialog | Native Windows colour dialog | Drawn swatch dialog |
| Shortcut modifier | `Control` (`Ctrl+S`) | `Control` (`Ctrl+S`) | `Command` mapped to `Control` (`⌘S`) |
| Move caret by word | `Control` + Arrows | `Control` + Arrows | `Option` + Arrows |
| Default dialog button | First on KDE, last on GNOME | First (left of Cancel) | Last (right of Cancel) |

## Quick start

### 1. Build a window with `UiApp` and JSON layouts

1. Add `HyperPresentation.App`, `HyperPresentation.Controls` and the platform packages you target:

   ```sh
   dotnet add package HyperPresentation.App
   dotnet add package HyperPresentation.Controls
   dotnet add package HyperPresentation.Platform.Linux
   dotnet add package HyperPresentation.Platform.Windows
   dotnet add package HyperPresentation.Platform.MacOS
   ```

   The macOS packages are built for `net10.0-macos` and `net11.0-macos`, so an app that runs on macOS adds one of those to its targets:

   ```xml
   <TargetFrameworks>net11.0;net11.0-macos</TargetFrameworks>
   ```

   On `net10.0-macos`, call `NSApplication.Init()` at the start of `Main`, as the .NET 10 macOS template does. The .NET 10 bindings refuse AppKit calls until it has run; on .NET 11 it is not needed.

2. Add a `SettingsView.ui.json` file to your project (compiled to C# automatically at build time), then open and run it:

   ```csharp
   using var model = new SettingsViewModel();
   using var view = new SettingsView(); // generated from SettingsView.ui.json
   using var window = UiApp.Open("my-app", view.Content, new("Settings", 560, 520));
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

See [`src/examples/HyperPresentation.Example`](src/examples/HyperPresentation.Example) for the complete Reading comfort example shown in the screenshots above.

### 2. Open a low-level window and draw frames directly

Apps that render custom graphics can use the platform packages directly without `HyperPresentation.Controls`:

```csharp
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

const RenderBackendPreference Preference = RenderBackendPreference.Gpu;

// The macOS target (net11.0-macos) defines MACOS; the plain target (net11.0) serves Windows and Linux.
#if MACOS
using var opened = HyperPresentation.Platform.MacOS.MacOSPlatform.Open(Preference);
#else
using var opened = OperatingSystem.IsWindows() ? HyperPresentation.Platform.Windows.WindowsPlatform.Open(Preference)
    : HyperPresentation.Platform.Linux.LinuxPlatform.Open("my-app", Preference);
#endif

var window = opened.Window;
var running = true;

using var events = window.Events.SubscribeSafe(windowEvent =>
{
    switch (windowEvent.Kind)
    {
        case WindowEventKind.Exposed:
        case WindowEventKind.Resized:
            Draw(window);
            break;
        case WindowEventKind.KeyDown when windowEvent.Key == Key.Escape:
            window.AskToClose();
            break;
        case WindowEventKind.CloseRequested:
            running = false;
            break;
    }
});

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
| `WindowEvent` | Delivers `Exposed`, `Resized`, `CloseRequested`, `TextInput` and platform-neutral `Key`, `PointerButtons` and `KeyModifiers` values. |
| `IFramePass` | Returned by `Backend.BeginFrame()`. Clears, fills rectangles, clips, fades layers and draws surfaces; disposing presents the frame. |
| `IRenderSurface` | Allocated from `Backend.Surfaces`. Upload premultiplied BGRA pixels once with `Write`; `DrawSurface` reuses the GPU texture on later frames. |
| `IAccessibilityBridge` | Attach your own `IAccessibleTree` with `opened.Accessibility.Attach(tree)` to publish roles, bounds, focus and text ranges to screen readers. |

## Controls and themes

`HyperPresentation.Controls` draws calm, predictable controls: soft rounded corners, subtle hover elevation, a clear two-pixel accent focus ring that never shifts layout, and full-contrast text. Disabled controls fade in place without jumping.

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
| ![Linux window in light mode](docs/images/linux.png) | ![Linux window in dark mode](docs/images/linux-dark.png) |

### Interactive views, menus and dialogs

| Data views, breadcrumbs and cards | Calendars, time pickers and accordions |
| --- | --- |
| ![SplitView with TreeView, sortable Table, Breadcrumb, Badge, ProgressRing and Meter](docs/images/data-views.png) | ![CalendarView, TimePicker, InfoBar and Accordion](docs/images/pickers.png) |
| **Menu bars and cascading submenus** | **Modal dialogs over dimmed windows** |
| ![MenuBar with File menu and Export submenu](docs/images/menus.png) | ![Modal Rename dialog over a dimmed window](docs/images/dialog.png) |

## All 55 layout elements

Every element below works both in C# (`HyperPresentation.Controls.Elements`) and in `*.ui.json` files. Full property and signal tables are generated directly from the code in [layout elements](docs/layout-elements.md).

### Layout and containers

| Element | What it does |
| --- | --- |
| `Column` | Stacks children vertically from top to bottom. |
| `Row` | Places children horizontally from start to end. |
| `Grid` | Aligns children in fixed-column rows (ideal for label-and-field forms); the last column takes spare width. |
| `Group` | Wraps controls inside a titled frame. |
| `Card` | Groups related details inside a softly raised surface box. |
| `ScrollView` | Scrolls content with the mouse wheel or scroll bar, skips off-screen drawing, and keeps focused controls in view. |
| `SplitView` | Places two panes side by side (or stacked) with a divider resized by pointer drag or arrow keys. |
| `Expander` | Shows or hides child controls under a collapsible disclosure heading. |
| `Accordion` | Stacks `Expander` sections so opening one automatically closes the previous one. |
| `Spacer` | Absorbs spare space along a `Row` or `Column` to push following elements to the far edge. |
| `Separator` | Draws a subtle dividing line across a `Column` or down a `Row`. |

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

### Text, inputs, choices and pickers

| Element | What it does |
| --- | --- |
| `Label` | Displays `body`, `hint`, `heading`, `title` or `error` text. |
| `Link` | Underlined interactive link activated by click, `Space` or `Enter`. |
| `Icon` | Standalone vector glyph at standard or double icon size. |
| `Badge` | Pill indicator for counts or short tags (`4 files`, `New`) tinted by `information`, `success`, `warning` or `error`. |
| `TextField` | Single-line, `password`, `search` (with clear button) or `multiLine` editor with clipboard, word-jump, suggestions and validation states. |
| `NumberBox` | Numeric field with increment/decrement steppers, range clamping, arrow/page-key stepping and typed input. |
| `CheckBox` | Two-state or three-state (`Mixed`) check option. |
| `Switch` | Sliding on/off toggle for settings that take effect immediately. |
| `RadioButton` | Single choice within a shared panel and group name. |
| `RadioGroup` | Column of radio choices bound cleanly through a single `SelectedIndex`. |
| `SegmentedControl` | Joined button strip for picking one mode out of a small set (`Tight`, `Normal`, `Roomy`). |
| `ComboBox` | Dropdown selector opened by click, `Space` or arrow keys. |
| `Slider` | Horizontal or vertical value track with optional step ticks. |
| `CalendarView` | Month grid starting on the culture's first weekday, navigated by arrows and `PageUp`/`PageDown`. |
| `DatePicker` | Compact date field that opens a popup `CalendarView` below itself. |
| `TimePicker` | Culture-aware 12-hour or 24-hour time input with keyboard and button stepping. |
| `ColorPicker` | Keyboard-navigable grid of named colour swatches (12 calm defaults or custom app palettes). |

### Data views, documents and feedback

| Element | What it does |
| --- | --- |
| `ListView` | Virtualised single-column list; 100,000 rows cost the same frame time as 10. |
| `TreeView` | Virtualised hierarchical tree expanded and collapsed with pointer or Left/Right/Enter keys. |
| `Table` | Virtualised multi-column table with click-to-sort headers and draggable column dividers. |
| `TileView` | Virtualised responsive grid of thumbnails or icons that releases off-screen surfaces automatically. |
| `SheetView` | Multi-threaded tiled document and page viewer with smooth zoom, pan, spreads and overlays. |
| `ImageView` | Aspect-preserving still image or video view backed by a render surface. Never stretches past 1:1 pixels. |
| `Canvas` | Focusable custom-drawn box (`ICanvasContent`) with pointer capture, cursor shapes and screen reader role/label. |

- **Command bars:** Set `wrap: true` in a JSON `ToolBar` or `MenuBar` to keep commands on screen as the bar narrows. Let the bar take its measured height so it has room for extra rows. Bind a `ToolButton`'s `icon` to an app-owned `IToolIcon`, and set `showText: false` to hide the label without changing its accessible name. Use `accessibleName` to name icon-only commands that have no text.
- **Popup menus:** Set `window.Host.OpenMenusOnHover = false` to make clicks and keys open menus and replace the list when entering a submenu. Choose **Back** or press Left or Escape to return. Long menus fit inside the window and scroll with the wheel and arrow keys in either mode.
- **Document tabs:** Set `TabStripTrailingSpace` to leave room for window controls. `TabView` reveals the header on selection, and the wheel pans the strip without changing selection. Use `TabStrip.TabAt` and `VisibleTabBounds` to preview or act on a background tab. Set `CanReorderTabs` to receive `ReorderRequested` on drop; call `MoveTab` only when the app accepts the move.
- **Scrollbar contrast:** Set `UiWindowOptions.ScrollBars` (or `ControlLook.ScrollBars` for a custom host) to keep the track visible at rest or override the thumb and track colors. The setting applies to both axes of every overflowing control that uses the shared scrollbar painter.

For content too large to lay out at once, call `canvas.SetScrollExtent(new(width, height))` with the full size in device pixels at the current zoom. The canvas keeps its normal layout size and adds bars where the content overflows. In `ICanvasContent.Paint`, use `canvas.Scroll.X` and `.Y` as the content origin visible at `frame.Bounds`' top-left corner, and draw just the tiles that intersect `frame.Clip`.

Call `canvas.ScrollTo(x, y)` for navigation, and subscribe to `canvas.ScrollChanged` for changes to the offset, extent or viewport. Use these APIs on the UI thread. Scroll offsets clamp when the viewport or zoomed extent changes. The content has first refusal on wheel and keyboard input; unhandled arrows, page keys, Home, End and wheel input scroll the canvas. Shift+wheel or a sideways wheel scrolls across. Press a bar's track to move by one viewport, or drag its thumb. You can also use these APIs on a named `Canvas` from a JSON layout.

Set `canvas.AccessibleContent` to an app-owned `IAccessibleTree` to publish its root below the canvas. Use device pixels relative to the canvas viewport for node bounds and hit tests. HyperPresentation maps IDs separately for each canvas and routes focus, actions, text and caret requests to the right source. Set the property to `null` on the UI thread to detach a document; the canvas does not dispose the source.
| `ProgressBar` | Determinate or indeterminate linear progress bar. |
| `ProgressRing` | Compact circular dot ring that fills clockwise from `0` to `1`. |
| `BusyIndicator` | Spinning ring for work of unknown duration (pauses motion automatically when reduced motion is active). |
| `Meter` | Quantity gauge (such as disk or cache usage) that shifts from green to amber (`Warning`) and red (`Critical`). |
| `InfoBar` | Dismissible banner tinted with a leading accent stripe for `information`, `success`, `warning` or `error` notices. |
| `EmptyState` | Centred glyph, heading and help line for views with no items yet. |
| `Popover` | Lightweight popup panel anchored under a button via `host.ShowPopover(popover, anchor)`. |

### Images and video

Set `ImageView.Image` to the output of `ImagePixels.LoadAsync(path, cancellationToken)` or `ImagePixels.Decode(bytes, cancellationToken)`. These methods use the HyperCodecs 2.0 format registry, not a list of extensions maintained by HyperPresentation. For SVG and SVGZ, use `LoadSvgAsync` or `RenderSvg` with the viewport size. `DecodeFrame` selects a composited GIF, APNG or WebP frame. Use `SaveAsync` with an extension that HyperCodecs can encode.

To play a local video, attach an `ImageView` to a `UiWindow` and call `window.PlayVideoAsync(view, path, cancellationToken)` from the window thread. Keep pumping the window while playback runs and observe the returned task for errors. HyperCodecs opens the file and decodes the first supported video track on a worker. Cancelling leaves the latest picture on screen. Closing the window or assigning a still image stops playback and releases it. This API plays the picture only, without audio.

### Host overlays, keyboard navigation and painters

When hosting an element tree directly in an `IPlatformWindow` (without `UiApp`), `ElementHost` manages layout, input, overlays and screen reader updates:

```csharp
var host = ElementHost.Attach(form, look);
host.Resize(new LayoutRect(0, 0, width, height));
using var redraw = host.Invalidated.SubscribeSafe(_ => window.RequestFrame());
using var input = window.Events.SubscribeSafe(e => ElementInput.Handle(host, e));
using var readers = ElementAccessibility.Attach(host);
opened.Accessibility.Attach(readers);

// Inside your Exposed frame pass:
ElementPainter.Paint(frame, host);
```

| Feature | How it works |
| --- | --- |
| Overlays | `host.ShowMenu(menu, x, y)`, `host.ShowPopover(popover, button)`, `host.ShowDialog(dialog)` and `host.ShowToast(text, kind)` (spoken to screen readers). |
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
| `ISheetOverlay` | Optional layer for drawing selections, highlights or links in sheet coordinates and handling pointer events over sheets. |
| `SheetRenderer` | Shared worker pool and tile cache across all `SheetView` instances in the application. |
| `ElementSheets` | Helpers to scroll a point into view (`Reveal`) and convert coordinates between the window and a sheet (`PointAt`, `PlaceOf`). |

### Self-contained text (`HyperPresentation.Text`)

- **No native font dependencies:** Reads TrueType (`.ttf`) and OpenType/CFF (`.otf`) tables directly in managed C#.
- **Bundled and fallback faces:** Ships Arimo (sans), Tinos (serif), Cousine (monospace) and Noto script faces, falling back to system fonts for CJK and additional scripts.
- **OpenType shaping:** Shapes ligatures, kerning, marks and complex scripts cleanly.
- **Cached glyph runs:** `FontTextPainter` rasterises anti-aliased runs into backend surfaces once and reuses them across frames with zero allocations.
- **App-drawn outlines:** Reuse an `OutlineRasterizer` to write closed `OutlineEdge` contours as coverage masks or premultiplied BGRA pixels in an existing surface. Coordinates are in surface pixels, with y increasing downward. Reverse the winding of holes; pass a straight-alpha ARGB color when drawing a surface.

## Declarative JSON layouts (`*.ui.json`)

Every `*.ui.json` file in a project referencing `HyperPresentation.Controls` is compiled into a partial C# class at build time. Point `$schema` at [`hyperpresentation-layout.schema.json`](src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json) (also packed inside the NuGet package's `schema` folder) for editor autocompletion.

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
| Custom two-way | `[UserChanges(nameof(MySignal))]` | Marks a property on your own `Element` subclass as two-way bindable in JSON layouts. |

### Build-time layout diagnostics

Layout mistakes fail the build with the exact line and column in the `.ui.json` file. `LayoutAnalyzer` reports them, so they also show in the editor as you type; the source generator reports nothing and writes no class for a layout with an error. See [layouts](docs/layouts.md) for the complete specification.

| Rules | What is checked |
| --- | --- |
| `HUI001`, `HUI002`, `HUI018`, `HUI019` | Valid JSON syntax, valid `class` name, required `root` element, and no duplicate layouts for one class. |
| `HUI003`, `HUI013`, `HUI017` | Known concrete element type with a parameterless constructor, and `children` only on panel types. |
| `HUI004`, `HUI005`, `HUI016` | Known writable property or signal, compatible literal value (ISO date, `#RRGGBB` colour, number), and valid enum member. |
| `HUI006`, `HUI007` | Unique element `name` values that are valid C# property identifiers. |
| `HUI008` - `HUI012`, `HUI014` | Resolvable `viewModel` type and member, compatible binding types, valid `twoWay` targets, and valid signal methods. |
| `HUI015`, `HUI021`, `HUI100` | Warnings for non-observable one-way bindings, unknown top-level keys, and undisposed `Bind(...)` return values. |

## Environment variables

Users and developers can override windowing and rendering settings without rebuilding:

| Environment variable | Values / Example | Effect |
| --- | --- | --- |
| `HYPERPRESENTATION_RENDER_BACKEND` | `gpu`, `auto`, `cpu`, `d3d11`, `d3d12`, `vulkan` | Forces a render backend (still falls back to `cpu` if unavailable). |
| `HYPERPRESENTATION_SCALE` | `1.5`, `2.0` | Overrides the detected display scale factor. |
| `HYPERPRESENTATION_OWN_WINDOW_FRAME` | `1` / `true` | Skips server-side Wayland title bars so the app draws its own frame. |

## Building and testing from source

Install the .NET 11 SDK (plus the .NET 10 runtime to run tests on both `net10.0` and `net11.0`):

```sh
cd src
dotnet build HyperPresentation.slnx -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Core.Tests/HyperPresentation.Core.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Windowing.Tests/HyperPresentation.Windowing.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Controls.Tests/HyperPresentation.Controls.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperPresentation.Controls.Generator.Tests/HyperPresentation.Controls.Generator.Tests.csproj" -v q --nologo
dotnet pack HyperPresentation.slnx -c Release -o ../artifacts/packages -v q --nologo
```

### Repository layout

| Folder | Contents |
| --- | --- |
| `src/HyperPresentation.*` | Shipped runtime libraries (`Core`, `Windowing`, `Text`, `Controls`, `App`, `Platform.*`, `Rendering.*`). |
| `src/HyperPresentation.Controls.Generator` | Incremental Roslyn source generator and analyzer for `*.ui.json` layouts. |
| `src/examples/HyperPresentation.Example` | Cross-platform Reading comfort sample app. |
| `src/tests` | Headless unit, rendering, accessibility and generator test suites. |
| `src/benchmarks` | BenchmarkDotNet suites and `allocations-explained.json` baseline. |
| `src/tools` | EventPipe allocation and CPU audit scripts plus the Direct3D shader compiler ([tools guide](src/tools/README.md)). |
| `docs` | [Layout format](docs/layouts.md), [generated element reference](docs/layout-elements.md), [platform comparison](docs/platform-comparison.md) and screenshots. |
| `icons` | HyperPresentation package and application icons. |

## Contributing and licence

Contributions, bug reports and feature requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request, and report security issues privately through [SECURITY.md](SECURITY.md).

Released under the MIT Licence. See [LICENSE](LICENSE).
