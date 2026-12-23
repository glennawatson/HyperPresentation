# Running in a browser

HyperPresentation runs in a web page as WebAssembly. The same controls, layouts, text and themes draw into one `<canvas>`, with no
Blazor, no JavaScript framework and no other library. The page's own APIs do the drawing: WebGPU, WebGL 2, or a 2D canvas for the CPU
back end.

## What you need

- The .NET 11 SDK with the `wasm-tools` workload: `dotnet workload install wasm-tools`.
- A head project that uses `Microsoft.NET.Sdk.WebAssembly` and references `HyperPresentation.Platform.Browser`.

## The head project

A browser head is one published program, so it targets `net11.0` alone. `UseMonoRuntime` set to `false` selects the CoreCLR runtime
for WebAssembly, not Mono.

```xml
<Project Sdk="Microsoft.NET.Sdk.WebAssembly">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <UseMonoRuntime>false</UseMonoRuntime>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="HyperPresentation.App" />
    <PackageReference Include="HyperPresentation.Platform.Browser" />
  </ItemGroup>
</Project>
```

The page needs a canvas whose `id` is the app's id, and the script that starts the runtime. When the page has no such canvas, the
window makes one that fills the page.

```html
<canvas id="my-app"></canvas>
<script type="module">
    import { dotnet } from './_framework/dotnet.js';
    const { runMain } = await dotnet.create();
    await runMain();
</script>
```

Publish the head and serve the `wwwroot` folder of the publish output with any static file server:

```sh
dotnet publish MyApp.Browser.csproj -c Release
```

`src/examples/HyperPresentation.Example.Browser` is a complete head. It shares every source file with the desktop heads.

## The program

A page cannot hold its thread, so a browser program awaits where a desktop one blocks. The same code runs on both:

```csharp
// A browser loads its page code here; a desktop has nothing to load.
await PlatformHost.PrepareAsync(CancellationToken.None);

using var window = UiApp.Attach(PlatformHost.OpenWindow("my-app", RenderBackendPreference.Gpu, options.Logger), content, options);

// A desktop window is read here until it closes. In a browser this follows the page's calls.
await window.RunAsync(CancellationToken.None);
```

An app class made from `app.ui.json` has `RunAsync(cancellationToken)` beside `Run()`, which does both steps.

## Render back ends

| `RenderBackendPreference` | What draws the window |
| --- | --- |
| `Gpu` | WebGL 2, then the CPU when the browser gives no WebGL 2 context |
| `WebGpu` | WebGPU, then WebGL 2, then the CPU |
| `WebGl` | WebGL 2, then the CPU |
| `Cpu` | The managed CPU back end, shown through a 2D canvas |

`Gpu` means WebGL 2 because not every browser has WebGPU yet. `BrowserWindow.FellBack` says when the CPU draws a window that asked for
a GPU.

When the browser takes the GPU away and gives it back, the window makes a new back end and publishes `IPlatformWindow.Reconnected`,
and `UiWindow` draws again.

## Threads

The WebAssembly runtime has one thread. The window is run by the page's calls: each event, each animation frame and a short rest
timer call the program, which answers through `IPlatformWindow.Turns`. Work that uses worker threads on a desktop, such as drawing the
tiles of a `SheetView`, takes turns on that one thread instead. On a runtime that has threads the same code uses them.

## Input

| Input | How it arrives |
| --- | --- |
| Pointer and wheel | The canvas's pointer and wheel events |
| Keys | The canvas's key events. Keys the browser keeps for itself, such as `F5` and `F12`, are left to it. |
| Input methods and on-screen keyboards | A text box nobody sees sits at the caret while a control takes text. What an input method builds arrives as `Compositions`, and settled text as typed characters. |
| Paste | The page's paste event, because a browser gives the clipboard only for a paste a person makes |
| Copy | The page's clipboard, when the browser allows it |

## Accessibility

The accessible tree is mirrored as ARIA elements inside the canvas, which is where a screen reader looks for a canvas's content. The
canvas is an `application`, and `aria-activedescendant` names the element with the focus. Using an element from a screen reader
focuses the control and does its first action. Announcements go to a live region beside the canvas.

## Files

A page is never told where a file is. `IPlatformWindow.PickPaths` opens the browser's chooser for files to open, copies each picked
file into the program's own temporary folder, and gives the copy's path. A browser opens a chooser only while it handles a press or a
key. A request to save, or to pick a folder, returns `null`, and the app shows its own chooser.

## Not there yet

- Layout icons are not baked for a browser head, and no favicon or web manifest is written from `app.ui.json`.
- Media goes through the managed media platform, which has not been tried in a browser.
- Message boxes and the colour chooser are the drawn ones.
- Pinch and other touch gestures are not read.

## Testing

`HyperPresentation.Platform.Browser.Tests` tests the window, the input and both GPU devices against fakes, with no browser.
`HyperPresentation.Platform.Browser.Page.Tests` publishes a test page and runs it in headless Chromium and Firefox when they are
installed, and skips a browser that is not. A check a browser cannot run, such as WebGPU in a browser without it, is skipped with
the reason.
