<p align="center">
  <img src="https://raw.githubusercontent.com/glennawatson/HyperUI/main/icons/HyperUI-512.png" alt="HyperUI logo" width="160" />
</p>

# HyperUI

HyperUI is a fast, toolkit-free UI layer for .NET on Linux, Windows and macOS. It opens a native window, draws into it with the GPU (or the CPU when there is no GPU), reports keyboard and pointer input, and publishes your app to screen readers.

It is the layer underneath an app, not a wrapped toolkit: there is no XAML and no GTK or Qt underneath. Your app decides what to draw. HyperUI gets it on screen quickly, on every platform, and makes it accessible. When you want ready-made controls, the optional `HyperUI.Controls` package draws calm, soft controls of its own and builds them from JSON layouts at compile time.

- **Native windows:** Wayland and X11 on Linux, Win32 on Windows, Cocoa on macOS.
- **GPU first:** Vulkan, Direct3D 11, Direct3D 12 and Metal, with a managed CPU backend as the fallback.
- **Accessible:** AT-SPI on Linux, UI Automation on Windows and NSAccessibility on macOS, all fed from one tree.
- **Controls:** buttons, check boxes, fields, sliders, tabs, menus and more in a calm, soft style, with optional KDE colour schemes, and JSON layouts turned into C# by a source generator.
- **Lean:** no reflection, trim and Native AOT safe, and no allocations on the frame path.
- **Modern .NET:** targets `net10.0` and `net11.0`.

## Packages

| Package | What it gives you |
| --- | --- |
| `HyperUI.Core` | Shared building blocks: the accessibility tree, pixel surfaces, layout rectangles, key and pointer types, native library loading. |
| `HyperUI.Windowing` | The contracts every platform implements: `IPlatformWindow`, `IRenderBackend`, `IFramePass`, `IAccessibilityBridge`, `AccessibleWindow` and backend selection. |
| `HyperUI.Text` | Text with no native font library: TrueType and OpenType reading, anti-aliased glyph rasterising, bundled Arimo, Tinos and Cousine faces, fallback to script and system fonts, and drawn runs kept as cached surfaces. |
| `HyperUI.App` | Runs an element tree or JSON layout as a native app window on any platform with one call: `UiApp.Run`. |
| `HyperUI.Controls` | Optional controls in a calm, soft style, an element tree with observable bindings, and the source generator that turns `*.ui.json` layouts into C#. |
| `HyperUI.Platform.Linux` | Wayland and X11 windows, with an AT-SPI accessibility server. Open a window with `LinuxPlatform.Open`. |
| `HyperUI.Platform.Windows` | Win32 windows, with a UI Automation provider. Open a window with `WindowsPlatform.Open`. |
| `HyperUI.Platform.MacOS` | Cocoa windows, with an NSAccessibility bridge. Open a window with `MacOSPlatform.Open`. |
| `HyperUI.Rendering.Cpu` | The managed CPU backend. Works everywhere and is always the fallback. |
| `HyperUI.Rendering.Vulkan` | Vulkan backend for Linux and Windows. |
| `HyperUI.Rendering.Direct3D` | Direct3D 11 backend for Windows. |
| `HyperUI.Rendering.Direct3D12` | Direct3D 12 backend for Windows. |
| `HyperUI.Rendering.Metal` | Metal backend for macOS. |

An app normally references only the platform packages it ships on. Each one brings in the windowing contracts and the render backends it uses.

## Platform support

| Platform | Window system | GPU backends, in the order tried | Fallback | Screen readers |
| --- | --- | --- | --- | --- |
| Linux | Wayland, then X11 (including XWayland) | Vulkan | CPU | AT-SPI: Orca |
| Windows | Win32 | Direct3D 11, Direct3D 12, Vulkan | CPU | UI Automation: Narrator, NVDA, JAWS |
| macOS | Cocoa | Metal | CPU | NSAccessibility: VoiceOver |

When no GPU backend starts, for example in a virtual machine without a GPU driver, the window falls back to the CPU backend on its own. Your app does not need to handle it.

## Getting started

Install the platform package for each operating system you target:

```sh
dotnet add package HyperUI.Platform.Linux
dotnet add package HyperUI.Platform.Windows
dotnet add package HyperUI.Platform.MacOS
```

### Open a window and draw

This program opens a window, draws a rectangle on every frame and closes when the user presses Escape or closes the window.

```csharp
using HyperUI.Core.Input;
using HyperUI.Core.Layout;
using HyperUI.Platform.Linux;
using HyperUI.Platform.MacOS;
using HyperUI.Platform.Windows;
using HyperUI.Windowing.Rendering;
using HyperUI.Windowing.Windows;
using ReactiveUI.Primitives;

const RenderBackendPreference Preference = RenderBackendPreference.Gpu;

// Each platform returns the window together with its screen reader bridge. Disposing it closes both.
using var opened = OperatingSystem.IsWindows() ? WindowsPlatform.Open(Preference)
    : OperatingSystem.IsMacOS() ? MacOSPlatform.Open(Preference)
    : LinuxPlatform.Open("my-app", Preference);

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

window.SetTitle("Hello HyperUI");
window.Show();

// Ask for the first frame. Call RequestFrame again whenever your content changes.
window.RequestFrame();

// The UI thread reads window events until the window closes. Other threads call window.Wake() to make it return early.
while (running)
{
    window.PumpEvents(100);
}

static void Draw(IPlatformWindow window)
{
    // Disposing the frame presents it.
    using var frame = window.Backend.BeginFrame();
    frame.Clear(0xFFEEF0FA);
    frame.FillRect(new LayoutRect(40, 40, 240, 140), 0xFF2F4F86);
}
```

On Linux, the first argument of `LinuxPlatform.Open` is your app's id: the name of its `.desktop` file without the extension. Compositors use it to show the right icon and to group your windows.

### How the pieces fit

1. **Window.** `IPlatformWindow` is the native window. Call `Show`, `SetTitle`, `SetSize`, `SetFullScreen`, `SetCursor` and the clipboard methods on it. It also offers the system file chooser through `PickPaths`.
2. **Events.** `PumpEvents` reads what the operating system queued and publishes each item on `Events` as a `WindowEvent`. Key, button and modifier codes are already translated into HyperUI's own `Key`, `PointerButtons` and `KeyModifiers` values, so your app never sees a platform code. Typed characters arrive as `TextInput` events and follow the user's keyboard layout.
3. **Frames.** Call `RequestFrame` when your content changes. The window answers with an `Exposed` event, and you draw a frame with `Backend.BeginFrame()`. A frame can clear, fill rectangles, clip, fade a layer and draw pixel surfaces.
4. **Pixel surfaces.** For content you draw yourself, such as text or images, ask `Backend.Surfaces` for an `IRenderSurface`. Fill it once with `Write`, as premultiplied BGRA, and draw it on each frame with `DrawSurface`. On a GPU backend the surface is a texture, so drawing it again is nearly free.
5. **Scale.** `IPlatformWindow.Scale` is the display's scale factor, such as `2.0` on a high-density display. Sizes in events and in `ClientSize` are device pixels.

### Make your app accessible

Screen readers read your app through an `IAccessibleTree`. Implement it over your app's own model: give each element an `AccessibleNode` with a role, a name, its states, its bounds and its children. Publish changes, such as focus moving or text changing, on `Changes`. Then attach the tree to the window's bridge:

```csharp
opened.Accessibility.Attach(myAccessibleTree);
```

The same tree drives AT-SPI, UI Automation and NSAccessibility. Text elements support reading by character, word and line through `AccessibleText`, and `TextBoundaries` and `TextRanges` do the boundary maths for you.

### Choose a render backend

Pass a `RenderBackendPreference` to `Open`. `Gpu` (the default) tries each GPU backend for the platform in turn, then the CPU. `Cpu`, `Direct3D11`, `Direct3D12` and `Vulkan` ask for one backend, and still fall back to the CPU when it cannot start. `opened.Window.Backend.Kind` tells you which backend is drawing.

Users can override the choice without a rebuild:

| Environment variable | Effect |
| --- | --- |
| `HYPERUI_RENDER_BACKEND` | Forces a backend: `gpu`, `auto`, `cpu`, `d3d11`, `d3d12` or `vulkan`. |
| `HYPERUI_SCALE` | Forces the display scale, for example `1.5`. |
| `HYPERUI_OWN_WINDOW_FRAME` | On Wayland, skips the compositor's title bar so the app can draw its own. |

## Controls

`HyperUI.Controls` draws calm controls: generously rounded frames with quiet outlines, a gentle lift on the control under the pointer, a clear focus ring in the accent on the control the keyboard is on, and soft shadows under menus and tool tips. Text keeps full contrast while everything around it stays low-key. Controls never jump: a disabled control fades but keeps its place, and the focus ring takes no room.

```sh
dotnet add package HyperUI.Controls
```

### Colours and sizes

A `ControlPalette` holds the colour sets KDE names (`Window`, `Button`, `View`, `Selection`, `Tooltip`, `Header`, `Complementary`), each with KDE's roles: backgrounds, the text colours, and the focus and hover decorations.

- `SoftPalettes.Light` and `SoftPalettes.Dark` are HyperUI's own calm schemes and the default.
- `BreezePalettes.Light` and `BreezePalettes.Dark` are KDE Plasma's schemes, for apps that want to match a KDE desktop.
- `KdeColorScheme.TryReadFile(KdeColorScheme.UserGlobalsPath(), out var palette)` reads the scheme the user chose in Plasma. Any `.colors` file works; a role the file leaves out comes from Breeze of the same brightness.

`ControlMetrics.For(scale, textPoints)` gives the sizes for a display scale and an interface text size. Controls that hold text grow with it, so a larger text size keeps every control readable and as easy to press.

### Drawing controls

Controls are drawn into a frame with static painters such as `ButtonPainter`, `CheckPainter`, `TextFieldPainter`, `SliderPainter`, `ScrollPainter`, `TabPainter`, `MenuPainter` and `TooltipPainter`. Each takes a `ControlLook` and a `ControlState` (hovered, pressed, focused, disabled, checked, default, mixed):

```csharp
using var shapes = new ShapeCache(window.Backend.Surfaces);
using var text = new FontTextPainter(window.Backend.Surfaces);
var look = new ControlLook(SoftPalettes.Light, ControlMetrics.For(window.Scale), shapes, text);

using var frame = window.Backend.BeginFrame();
SurfacePainter.Window(frame, look, new LayoutRect(0, 0, width, height));
ButtonPainter.Draw(frame, look, new LayoutRect(20, 20, 120, 32), "Open", ControlState.Default);
```

Rounded corners, glyphs and shadows are drawn once into small surfaces of the window's own render backend and then only placed, with solid rectangles for everything straight. A frame of controls costs the backend no more than rectangles and cached pictures, on the GPU and the CPU alike. Make a new `ShapeCache` when the backend changes.

Text comes from `HyperUI.Text`, which needs no native font library. `FontTextPainter` reads the bundled Arimo (sans), Tinos (serif) and Cousine (mono) faces, rasterises each run once with anti-aliasing into a surface of the backend, and then only places it, so a frame of kept labels allocates nothing. Characters the bundled faces lack, such as Thai, Devanagari or CJK, take a bundled Noto script face or a system font that has them. Pass your own `ITextPainter` instead if your app already has a font engine.

### Element trees

For whole forms, build a tree of elements. Panels lay the others out: `Column` and `Row` one after another, `Grid` in label-and-field columns, `Group` under a heading, `Expander` under a heading that opens and closes, `SplitView` either side of a divider the user drags, `ScrollView` in a scrolled box, `DialogButtons` in the platform's order, and `ToolBar` and `StatusBar` along the window's edges. Inside them go `Label`, `Link`, `Button`, `ToolButton`, `CheckBox`, `RadioButton`, `Switch`, `SegmentedControl`, `TextField` (plain, password, search or multi-line), `NumberBox`, `Slider`, `ProgressBar`, `BusyIndicator`, `ComboBox`, `DatePicker`, `CalendarView`, `ColorPicker`, `ListView`, `TreeView`, `Table`, `ImageView`, `SheetView`, `InfoBar`, `Separator` and `Spacer`; `Card` holds one thing's details in a raised box, `Accordion` keeps one `Expander` open at a time, `Breadcrumb` links back up a trail of places, `Icon` shows a glyph, `Badge` a count, `ProgressRing` and `Meter` a level, and `EmptyState` a calm message where a view has nothing yet. Labels come as body, hint, heading, title or error text. Every element with its members is in [layout elements](docs/layout-elements.md), and [the platform comparison](docs/platform-comparison.md) sets each beside its AppKit, WinUI, Qt and GTK counterpart. A `ListView`, `TreeView` or `Table` only lays out and draws the rows in view, so a hundred thousand rows cost a frame what ten do. A `MenuBar` holds `MenuItem` titles whose children are their menus, with separators, checkable items and submenus; `host.ShowMenu(menu, x, y)` shows a `Menu` on its own, as for a right click. The pointer opens and chooses, the arrows walk menus, submenus and the bar, Enter chooses, Escape closes one menu, F10 opens the bar, and each item's `ShortcutKey` with `ShortcutModifiers` chooses it from anywhere in the window. Menu items can carry a glyph, be headings, or form a set of choices ticked with a dot. A `TabView` shows one `TabPage` at a time under a strip of tabs, keeps one size whichever page is open, and turns pages with a click, the arrows on its strip, or Control+Tab and Control+PageDown from anywhere in it. A closable page's tab has a close button that, like Delete on the strip, signals `CloseRequested`. Drag the edge between two of a `Table`'s headings to resize its columns. Text fields select with Shift and the pointer, move by word with Control (Option on macOS), and copy, cut and paste through the window's clipboard. A `DatePicker` opens its calendar in a popup under itself that a press outside or Escape closes. `host.ShowPopover(popover, button)` opens a small panel of controls under its button, and `host.ShowToast(text, kind)` shows a short notice over the bottom of the window for as long as it takes to read, spoken to screen readers. `host.ShowDialog(dialog)` shows a `Dialog` over a dimmed window: the keyboard and pointer stay inside it, Enter presses its default button, Escape closes it and the keyboard goes back where it was. A `ScrollView` scrolls with the wheel and follows the keyboard, so tabbing never lands on a control out of sight, and controls scrolled out of view are not drawn at all. An `ElementHost` owns a tree in a window:

```csharp
var host = ElementHost.Attach(form, look);
host.Resize(new LayoutRect(0, 0, width, height));
using var redraw = host.Invalidated.SubscribeSafe(_ => window.RequestFrame());
using var input = window.Events.SubscribeSafe(e => ElementInput.Handle(host, e));

// On each Exposed event:
ElementPainter.Paint(frame, host);
```

Input behaves as in KDE applications: Tab and Shift+Tab move in reading order and show the focus ring, Space presses or toggles, Enter presses the default button, the arrow keys move sliders, radio sets and combo box lists, and Escape closes a list. A click only counts when it is released over the control it started on.

Each element reports the user's changes as observables, such as `Button.Clicked`, `CheckBox.CheckedChanged` and `TextField.TextChanged`. Changes made from code are not reported, so a binding never echoes.

Screen readers read an element tree too. Attach it to the window's bridge and each frame tells the reader where the keyboard went and what changed:

```csharp
using var readers = ElementAccessibility.Attach(host);
opened.Accessibility.Attach(readers);
```

Each element is published with its role, name, states and actions: headings with their level, radio buttons as "2 of 3", text fields with their text and caret. Readers can press buttons, toggle check boxes, move the keyboard and place the caret.

### Sheets: documents, pages and large images

A `SheetView` shows an app's sheets, such as a document's pages, and does everything around them: it lays them out one a row or as spreads, scrolls by the wheel, the keys, its scroll bars and a grab, zooms with Control and the wheel or the keys around the point held still, easing unless motion is reduced, and fits to width or page as the window changes size. It renders in tiles on background threads, asks first for what is in view, then the rows just past it, then previews further ahead in the direction of scrolling, and shows a preview, then the last sharp zoom, until each tile arrives. Steady and scrolling frames allocate nothing.

The app supplies the sheets and nothing else. An `ISheetSource` gives their count and sizes and renders a region of one into pixels; an `ISheetOverlay` draws over a sheet and takes the pointer on it, in the sheet's own units, for selections, marks and links. One `SheetRenderer` holds the render threads and the tile cache for every view in the app:

```csharp
using var renderer = new SheetRenderer(window.Platform.Backend.Surfaces);
var pages = new SheetView { Source = document, Renderer = renderer, Fit = SheetFit.Width, Grow = 1 };
using var turned = pages.CurrentSheetChanged.SubscribeSafe(page => status.Text = $"Page {page + 1}");
```

Setting `CurrentSheet` or `Zoom` from code moves the view without signalling; `ElementSheets.Reveal` scrolls a point of a sheet into view, and `ElementSheets.PointAt` and `PlaceOf` map between the window and a sheet.

### Run an app

`HyperUI.App` opens the right native window for the platform and runs a tree in it, redrawing only when something changed, routing input, showing tool tips after the pointer rests, and publishing the tree to screen readers:

```csharp
using var model = new SettingsViewModel();
using var view = new SettingsView();             // generated from SettingsView.ui.json
using var window = UiApp.Open("my-app", view.Content, new("Settings", 560, 520));
using var bindings = view.Bind(model);
window.Run();
```

Dialogs use the system's own where it has one. `MessageDialogs.Show(window, new MessageRequest(title, message, MessageKind.Question, MessageButtons.YesNoCancel))` shows the Windows message box or a macOS `NSAlert`, with the buttons in the system's language and order, and draws a dialog with the desktop's button order on Linux, where there is no system one. `window.Platform.PickPaths(request)` opens the system file chooser (the desktop portal on Linux, `NSOpenPanel` on macOS, the shell dialog on Windows), offering the request's `Filters`. `ColorDialogs.Show(window, title, initial)` opens the Windows colour chooser, and a dialog of calm swatches elsewhere.

`window.Restyle(window.Options with { Palette = SoftPalettes.Dark, TextPoints = 12 })` changes colours or text size while the app runs, and `window.Close()` ends `Run`. `UiWindow.Attach` runs a tree in any `IPlatformWindow` you opened yourself. [`src/examples/HyperUI.Example`](src/examples/HyperUI.Example) is a complete settings window built this way.

### Declare views in JSON

Add a `*.ui.json` file to your project and the source generator writes a partial class from it at build time. There is no reflection and no parsing when the app runs, so views are trim and Native AOT safe. For completion while you type, point the layout's `$schema` at [`hyperui-layout.schema.json`](src/HyperUI.Controls/Declarative/hyperui-layout.schema.json), which also ships in the package's `schema` folder.

```json
{
  // Comments are allowed.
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

- **Elements.** `type` names an element class: a bare name from `HyperUI.Controls.Elements`, or the full name of your own class that derives from `Element`. Other members set its properties in camel case. Enums are written by member name, dates as ISO dates, colours as `#RRGGBB`, lists as arrays, a table's rows as nested arrays and tree items as text or `{ "text", "children" }`. `children` fills a panel.
- **Bindings.** `{ "bind": "Member" }` binds a property to a view model member. An `IObservable<T>` member is followed, so every value reaches the element. A plain member is read once; the generator warns unless you write `"mode": "oneTime"`. `"mode": "twoWay"` also writes the user's changes back, to a member that is both `IObservable<T>` and `IObserver<T>` (such as a `Signal<T>`) or to a settable property. `"invert": true` turns a bool over.
- **Signals.** `"clicked": "Save"` sends an element's signal to a view model method that takes nothing or the signal's value, or to an `IObserver<T>` member.

The generated half gives you `Content`, the tree, built on first use; a property for each named element; and `Bind(viewModel)`, which returns the subscriptions. Keep and dispose them with the view:

```csharp
public sealed partial class SettingsView : IDisposable
{
    private IDisposable? _bindings;

    public void Show(SettingsViewModel model) => _bindings = Bind(model);

    public void Dispose()
    {
        _bindings?.Dispose();
        Content.Dispose();
    }

    // Optional: finish the tree in code once it is built.
    private partial void OnBuilt(Column content) => DarkMode.ToolTip = "Follows the desktop";
}
```

Write `OnBuilt(root)` or `OnBound(viewModel, bindings)` in your half to finish the tree or add bindings in code; the generator declares a hook only when you write it, with your access modifier.

To make a property of your own element bindable both ways, mark it with `[UserChanges(nameof(MyChanges))]`, where `MyChanges` is the `IObservable<T>` that reports the user's changes.

[Layouts](docs/layouts.md) is the full format, and [layout elements](docs/layout-elements.md) lists every element's members; a test writes that page and the schema from the element types, so they never fall behind.

Mistakes are build errors at their line and column in the layout:

| Rule | Problem |
| --- | --- |
| HUI001 | The layout is not JSON. |
| HUI002 | `class` is missing or not a class name. |
| HUI003, HUI017 | The element type is unknown, or cannot be built with `new T()`. |
| HUI004, HUI005, HUI016 | The property is unknown or read-only, the value does not fit its type, or the enum member is unknown. |
| HUI006, HUI007 | An element name is used twice, or cannot be a property name. |
| HUI008, HUI009, HUI014 | The view model or its member is not found, or the layout binds without a view model. |
| HUI010, HUI011, HUI012 | A binding does not fit the property, cannot be two-way, or a signal cannot reach its member. |
| HUI013, HUI018, HUI019 | Children on an element that is not a panel, no `root`, or two layouts for one class. |
| HUI015, HUI021 | Warnings: a bound member is not observable, or a layout member is unknown. |
| HUI100 | Warning: the result of `Bind` is dropped, so the bindings are never disposed. |

## Build from source

Use the .NET 11 SDK, and install the .NET 10 runtime to run the tests on both target frameworks.

```sh
cd src
dotnet build HyperUI.slnx -v q --nologo
dotnet test --project "$PWD/tests/HyperUI.Core.Tests/HyperUI.Core.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperUI.Windowing.Tests/HyperUI.Windowing.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperUI.Controls.Tests/HyperUI.Controls.Tests.csproj" -v q --nologo
dotnet test --project "$PWD/tests/HyperUI.Controls.Generator.Tests/HyperUI.Controls.Generator.Tests.csproj" -v q --nologo
```

Tests that need a particular platform, such as the Win32, Cocoa or Xvfb window tests, are skipped elsewhere with the reason. CI runs every test on Linux, Windows and macOS, on x64 and Arm.

Pack the libraries into a local feed:

```sh
dotnet pack HyperUI.slnx -c Release -o ../artifacts/packages -v q --nologo
```

## Repository layout

| Folder | What is in it |
| --- | --- |
| `src/HyperUI.*` | The libraries listed under [Packages](#packages). |
| `src/HyperUI.Controls.Generator` | The JSON layout source generator and its analyzer, shipped inside the `HyperUI.Controls` package. |
| `src/tests` | `HyperUI.Core.Tests`, `HyperUI.Windowing.Tests`, `HyperUI.Controls.Tests` (which also draws every control in the soft and Breeze schemes to `gallery-*.png`), `HyperUI.Controls.Generator.Tests`, and `HyperUI.CocoaWindowRun`, a small program the macOS window tests start. |
| `src/benchmarks` | BenchmarkDotNet benchmarks for the frame path, and the allocation harness. |
| `src/tools` | Allocation and CPU audits, benchmark comparison, and the Direct3D shader compiler. See [the tools readme](src/tools/README.md). |
| `icons` | The HyperUI logo. |

## Performance

Speed and low allocation are core requirements. Every feature has a BenchmarkDotNet benchmark, and the frame path must not allocate. Allocations are measured with EventPipe, not `MemoryDiagnoser`:

```sh
dotnet run -c Release -f net11.0 --project src/benchmarks/HyperUI.Benchmarks -- --filter '*RenderBackendFrame*'
dotnet run --file src/tools/AuditAllocations.cs -- '*RenderBackendFrame*'
```

An allocation that cannot be removed is explained in `src/benchmarks/allocations-explained.json`.

## Contributing

Bug reports, feature requests and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md). Report security problems privately, as [SECURITY.md](SECURITY.md) describes.

## Licence

MIT. See [LICENSE](LICENSE).
