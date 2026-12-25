# Running in a browser

HyperPresentation runs in a web page as WebAssembly. The same controls, layouts, text and themes draw into one `<canvas>`, with no
Blazor, no JavaScript framework and no other library. The page's own APIs do the drawing: WebGPU, WebGL 2, or a 2D canvas for the CPU
back end.

## What you need

- The .NET 11 SDK with the `wasm-tools` workload: `dotnet workload install wasm-tools`.
- A head project that uses `Microsoft.NET.Sdk.WebAssembly` and references `HyperPresentation.Platform.Browser`.

## The head project

A browser head is one published program, so it has one target framework. It runs on one of two .NET runtimes for WebAssembly, and
the target framework chooses which build of the libraries it loads.

### Mono, compiled ahead of time (the default)

```xml
<Project Sdk="Microsoft.NET.Sdk.WebAssembly">
  <PropertyGroup>
    <TargetFramework>net11.0-browser</TargetFramework>
    <RunAOTCompilation Condition="'$(Configuration)' == 'Release'">true</RunAOTCompilation>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="HyperPresentation.App" />
    <PackageReference Include="HyperPresentation.Platform.Browser" />
  </ItemGroup>
</Project>
```

A Release publish compiles the whole program to WebAssembly ahead of time. Mono refuses that in a Debug build, where the program is
interpreted, so measure speed on a Release publish.

The head targets `net11.0-browser`, not `net11.0`. The libraries a page loads have a build for each. The `net11.0` build uses
.NET 11's runtime async methods, which Mono cannot run: a Mono page that loads it stops with `InvalidProgramException`. The
`net11.0-browser` build is the same code compiled without them.

### CoreCLR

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

This head loads the `net11.0` build, with runtime async. The .NET 11 SDK cannot compile a CoreCLR page ahead of time, so the
program is interpreted and heavy managed work is many times slower than on Mono. From the .NET 12 SDK on, `PublishReadyToRun` set to
`true` compiles it.

### In this repository

The example, the page the browser tests load and the benchmark page take their runtime from `src/BrowserRuntime.props`. Mono is the
default. Pass `-p:HyperPresentationBrowserRuntime=CoreClr` to build, test or publish one on CoreCLR. On CoreCLR the file sets
`PublishReadyToRun` only when the SDK in use is version 12 or later, so nothing needs that SDK.

With an [`app.ui.json`](app-description.md), the build writes the page too: `index.html` in the web root. It has:

- the app's name, description and language, and links to its icons and manifest
- a canvas whose `id` is the app's id
- a loading screen with the app's icon and name, shown while the program downloads and starts
- the script that starts the runtime, and shows why in the page when the program cannot start
- the registration of the worker that keeps the app working with no network (see below)

The loading screen is plain HTML and CSS, so it shows before any script runs. It follows the system's light or dark colours, and
stops moving for a person who asked for less motion. It goes when the window shows its first frame.

A project with its own `wwwroot/index.html` keeps its own. Such a page needs the script that starts the runtime, and may have a
canvas whose `id` is the app's id. When the page has no such canvas, the window makes one that fills the page.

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
| Touch | One finger is the pointer. Two fingers moving together scroll, as a wheel does. Two fingers moving apart or together zoom, as a wheel with `Ctrl` held does, so a `SheetView` zooms under a pinch. A second finger cancels the first finger's press, so a pinch never clicks. |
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
key.

A request to save gives one path in the program's temporary folder, named as the request asks. The app writes its file there as it
would on a desktop. Once the file is there and has stopped changing for half a second, the page hands it to the person as a
download and removes it. The browser puts the download where its own settings say, and asks for a place when it is set to. This is
the one way every browser lets a page save a file. An app that never writes the file is given up on after two minutes.

A request to pick a folder returns `null`, and the app shows its own chooser.

## Saved state

A page's file system is memory, so on its own nothing a program writes outlives a reload. The platform keeps the files under the
user's profile folder (`Environment.SpecialFolder.UserProfile`, which is where settings and app state go) in the browser's private
file system for the site:

- When the platform loads, the kept files are put back before the program reads anything.
- After a press or a key, once input has been quiet for a moment, files that changed are written to the browser, and files that
  are gone are removed. The same happens at once when the page is hidden or left.
- A browser with no private file system keeps nothing, and the program runs as before.

The browser may still clear a site's storage when the device is short of space.

## Working with no network

The build writes `service-worker.js` beside the page, and the page registers it. The worker asks the network first and keeps a copy
of every answer from the app's own site. When the network does not answer, it gives the copy back. So a person with a network
always gets the app as it is now, never an old copy, and a person without one gets the app as it last loaded. A project with its
own `wwwroot/service-worker.js` keeps its own.

## Text

Where a page interprets the program's code (a Debug build, or CoreCLR on the .NET 11 SDK), filling a glyph's outline in managed
code is about a hundred times slower than on a desktop. So in a page each glyph's outline is filled by the browser's own canvas, and only once: the filled glyph is
kept, and a label is put together by copying its glyphs. Layout, shaping and the outlines themselves are the program's own, the
same as on a desktop, so text sits in the same place. Only the smoothing at a glyph's edge is the browser's.

The same cache of filled glyphs is used on every platform, filled there by the managed code. A glyph is kept for each quarter
pixel its pen can sit at, up to a size of 64 pixels. Larger text is filled as one path, as before.

The CPU back end in a page does not use the browser's fill, so its text is slow to draw the first time.

## Icons and the web manifest

A browser head is the `Browser` end point. The icons its layouts declare are baked into the program at build time, as they are for
a desktop head, in the packed format that both the WebGPU and the WebGL 2 back end read.

With an [`app.ui.json`](app-description.md), the build also writes these into the web root, so they are served and published with
the page:

```text
index.html                 the page, with its loading screen
service-worker.js          keeps the app working with no network
manifest.webmanifest       the app's name, description and language, and the two icons below
favicon.ico                the tab's icon
apple-touch-icon.png       180 pixels, for an Apple home screen
icons/icon-192.png         for a launcher
icons/icon-512.png         for a splash screen
icon.svg                   only for an SVG source
```

The icon files are written only when the description names an `icon`. A file of the same name in the project's own `wwwroot` is
left in charge. The page the build writes names them. A page of the project's own names them itself:

```html
<link rel="icon" href="favicon.ico" sizes="any" />
<link rel="apple-touch-icon" href="apple-touch-icon.png" />
<link rel="manifest" href="manifest.webmanifest" />
```

## Media

`PlatformHost.CreateMedia()` gives the browser's video decoder, the managed decoders of HyperCodecs and the page's sound, so a
`MediaPlayer` plays in a page as it does on a desktop.

H.264, VP8, VP9 and AV1 video is decoded by the browser's own decoder (WebCodecs), which uses the machine's hardware where it
can and works off the page's thread. The player asks the browser first whether it can decode the video. When it cannot, the
managed decoder of HyperCodecs takes over, on the page's one thread, and so does every other codec. Limits to know:

- Each picture is read back from the browser as pixels and copied once, so a very large video still costs the page's thread
  that copy.
- VP9 is asked for as profile 0 at eight bits. A file in another profile is refused by the browser and goes to the managed
  decoder.

Sound goes to the browser's Web Audio. A page's thread may never wait, so a write never waits. The player waits between writes
instead, and stays about a fifth of a second ahead of what is heard.

A browser holds a page's sound back until a person has used the page. Until then the media plays in time and unheard, and the
sound joins in at the first press or key.

A `Source` path names a file in the page's own file system: one the program wrote there, or one a person picked (see Files).
`Load(stream)` plays media the program fetched itself.

## Back, forward and links

A page's address says where in the app its window is, as the part after the `#`. The window reads and writes it through three
members of `IPlatformWindow`, which do nothing on a desktop:

- `Place` is the place the address names now. Read it at start, so a link opens the app there.
- `SetPlace(place)` moves the address and adds a step to the browser's history, so Back returns to the place before. The same
  place again adds nothing, and an empty place is the app's start.
- `PlaceChanged` tells each move the person makes: Back, Forward, a typed address and a link. A move the app makes itself is
  not told back to it.

The app decides what its places are called and which screen each one shows.

## Dropped files

Files a person drags from the desktop onto the canvas arrive on the window's `Drops` and `FileDrops`, as they do on a desktop
window, with the place they were let go. A page is never told where a file is, so each one is copied into the page's own
file system and the app is given that path.

## Leaving with unsaved work

A person closing the tab, reloading or going to another site asks the window to close, as a desktop window's close button does.
An app that sets `QuitRequest.Cancel` on `UiWindow.CloseRequested` has the browser ask its person whether to leave. The words
of that question are the browser's own, and a browser asks only after the person has used the page.

## Right-to-left text

Text is laid out by the toolkit's own shaper on every platform, so a page shows mixed-direction text as a desktop window does.
It follows the Unicode bidirectional algorithm, including the explicit embedding, override and isolate controls, and paired
brackets, which take the direction of the text they enclose.

## Not there yet

- Message boxes and the colour chooser are the drawn ones.

## Measuring

The window marks two moments on the browser's performance timeline, which the browser's own tools show:

- `hyperpresentation-program`: the platform's script has loaded, so the program is running.
- `hyperpresentation-first-frame`: the window has shown its first frame.

Two tools measure a head in a real browser. Both start the browser themselves, so run them outside any command sandbox.

```sh
dotnet run --file src/tools/MeasureBrowserStartup.cs -- chromium path/to/publish/wwwroot --loads 5
dotnet run --file src/tools/RunBrowserBenchmarks.cs -- chromium --filter WebFrame
```

`MeasureBrowserStartup` loads a published head several times, each with an empty browser profile, and prints when the last file
arrived, when the program ran and when the first frame showed, with the size of what was sent.

`RunBrowserBenchmarks` publishes `src/benchmarks/HyperPresentation.Browser.Benchmarks` and runs it in the browser. BenchmarkDotNet
cannot run in a page, so the page times the same benchmark classes itself and reports each mean with its error, the bytes
allocated, and the time of the very first call. The first call matters in a page: the runtime prepares each method the first
time it runs, which is most of what a person waits for at start-up. The calls are written at build time by a source generator,
so the page uses no reflection.

## Testing

`HyperPresentation.Platform.Browser.Tests` tests the window, the input, the sound output and both GPU devices against fakes, with no
browser. `HyperPresentation.Platform.Browser.Page.Tests` publishes a test page and runs it in headless Chromium, in headless Firefox
and in a Chromium window on the display, when they are there, and skips what is not. A check a browser cannot run, such as WebGPU
in a browser without it, is skipped with the reason.

In Chromium the tests also drive the page as a person does, through the browser's own debugging protocol: a real press and key, an
input method's composition, a two-finger pinch, and the file chooser opened by a press. They read the browser's accessibility tree
too. Firefox has no such protocol the tests speak, so those checks are skipped there.

## The page's scripts

The platform's JavaScript is embedded in its assemblies and imported from memory, so a page fetches none of it. The window has
one module (`Browser.js`), and saved state, the ARIA mirror, sound and video each have their own (`BrowserStorage.js`,
`BrowserAria.js`, `BrowserSound.js`, `BrowserVideo.js`). The quad devices have three (`QuadDevice.js`, `WebGl2.js`, `WebGpu.js`).

The scripts are held to the standard the analyzers hold the C# code to, in JavaScript's own style. `ScriptStyleTests` fails the
build's tests when a script breaks it:

- Every function, and every value a module keeps, has a `/** ... */` comment that says what it is.
- A function's comment names each parameter in order with `@param {type} name text`, and says what it gives back with
  `@returns {type} text`. An `async` function always has a `@returns`.
- A number with a meaning has a name: any number but 0 and 1 is declared once as a constant of the module.
- Values are declared with `const` or `let`, never `var`.
- No line is longer than 200 characters.
