# The app description: `app.ui.json`

One file at the root of your app's project says who the app is. Point your editor at the schema to get completion:

```json
{
  "$schema": "https://raw.githubusercontent.com/glennawatson/HyperPresentation/main/src/HyperPresentation.Controls/Declarative/hyperpresentation-app.schema.json",
  "name": "Example",
  "id": "org.example.app",
  "version": "1.0.0",
  "publisher": "Example Ltd",
  "description": "Keeps example files",
  "languages": ["en-AU"],
  "fileTypes": [
    { "name": "Example file", "extensions": [".exd"], "mediaType": "application/x-example", "role": "editor" }
  ],
  "links": [{ "scheme": "example", "name": "Example link" }],
  "singleInstance": true,
  "mainLayout": "Views/MainView.ui.json",
  "window": { "width": 900, "height": 600, "minimumWidth": 400, "minimumHeight": 300 },
  "permissions": ["camera"],
  "macos": { "usageDescriptions": { "camera": "To photograph a page" } }
}
```

The file may hold `//` and `/* */` comments. It is checked as you type and when you build. The build makes each system's files from it: see [What the build makes](#what-the-build-makes).

## Members

| Member | Meaning | When left out |
| --- | --- | --- |
| `name` | The name people see. | Required. |
| `id` | A reverse domain name: two or more parts of letters, digits, `-` and `_`, none starting with a digit. | Required. |
| `version` | Two to four numbers from 0 to 65535. | The build's version: `-p:Version`, git versioning, or 1.0.0. |
| `publisher` | Who publishes the app. | Empty. |
| `description` | A short line saying what the app does. | Empty. |
| `copyright` | The copyright line. | Empty. |
| `icon` | The picture the icons are made from, relative to this file. | No icon. |
| `languages` | BCP 47 tags; the first is the app's own language. | None listed. |
| `fileTypes` | The files the app opens: `name`, `extensions`, `mediaType`, and `role` (`viewer` or `editor`). | None. |
| `links` | The link schemes the app opens: `scheme` and `name`. | None. |
| `singleInstance` | A second launch is handed to the running app. | `false`. |
| `mainLayout` | The main window's layout, relative to this file. | None. |
| `class` | The full name of your app class. The build writes half of it: see [The app class](#the-app-class). | No class is written. |
| `window` | `width`, `height`, `minimumWidth`, `minimumHeight` in device independent pixels. | The system chooses. |
| `theme` | `system`, `light`, `dark`, `highContrast` or `highContrastDark`. | `system`. |
| `themes` | What the app changes about each built-in theme: colours, icon tones and styles. See [change how an app looks](theming.md). | The themes as they come. |
| `density` | `compact` or `comfortable`: how much room controls have. | `compact`. |
| `textSize` | The interface text size in points, from 8 to 28. | 10. |
| `permissions` | Any of `camera`, `location`, `microphone`, `network`, `notifications`. | None. |

## Settings for one system

| Member | Meaning | When left out |
| --- | --- | --- |
| `windows.name` | The name on Windows. | `name`. |
| `windows.longPaths` | Ask for paths longer than 260 characters. | `true`. |
| `windows.dpiAwareness` | `perMonitorV2`, `system` or `unaware`. | `perMonitorV2`. |
| `windows.executionLevel` | `asInvoker`, `highestAvailable` or `requireAdministrator`. | `asInvoker`. |
| `linux.name` | The name on Linux. | `name`. |
| `linux.program` | The program the desktop entry starts. | The built program. |
| `linux.categories` | Menu categories, one of them a [main category](https://specifications.freedesktop.org/menu-spec/latest/category-registry.html). | None. |
| `linux.keywords` | Words a menu search finds the app by. | None. |
| `linux.terminal` | The program runs in a terminal. | `false`. |
| `linux.license` | The SPDX id of the app's licence. | Empty. |
| `macos.name` | The name on macOS. | `name`. |
| `macos.bundleIdentifier` | The bundle identifier. Needed when `id` has `_`, which macOS does not take. | `id`. |
| `macos.category` | A `public.app-category` identifier. | None. |
| `macos.minimumSystemVersion` | The oldest macOS the app runs on, 26.0 or later. | 26.0 |
| `macos.usageDescriptions` | Why the app asks for `camera`, `location` and `microphone`. Each one in `permissions` needs a reason. | None. |

## What the build makes

An app project reads the `app.ui.json` beside its project file. Set the `HyperPresentationAppDescription` property to read another. A library reads none. The files are made for each end point the app is built for.

Every system gets the `id`, `name`, `version`, `publisher`, `description` and `copyright` as the assembly's product, title, version, company, description and copyright. A `version` named here replaces the build's, including one taken from git tags. Leave it out to keep the build's version: the program's `Version` constant is the build's informational version without the part after `+`, and the system files take its numbers only. MinVer and Nerdbank.GitVersioning run first; name another versioning target in `HyperPresentationVersionTargets`. Icons are described in [App icons](app-icons.md).

| System | What is made | Specification |
| --- | --- | --- |
| Windows | The executable's version resource, from the assembly's attributes. | [VERSIONINFO](https://learn.microsoft.com/windows/win32/menurc/versioninfo-resource) |
| Windows | An application manifest: DPI awareness, long paths, UTF-8 code page, execution level, Windows 10 and 11. Your own `ApplicationManifest` wins. | [Application manifests](https://learn.microsoft.com/windows/win32/sbscs/application-manifests), [UTF-8](https://learn.microsoft.com/windows/apps/design/globalizing/use-utf8-code-page) |
| Windows | `<id>.reg` beside the program, registering file types and link schemes for the current user. Your installer replaces `{InstallFolder}`. | [File types](https://learn.microsoft.com/windows/win32/shell/fa-file-types), [URI schemes](https://learn.microsoft.com/previous-versions/windows/internet-explorer/ie-developer/platform-apis/aa767914(v=vs.85)) |
| macOS | `Info.plist` keys in the `.app` bundle: names, identifier, version, languages, category, oldest system, reasons for permissions, document types, exported types and URL schemes. | [Information property list](https://developer.apple.com/documentation/bundleresources/information-property-list), [Defining types](https://developer.apple.com/documentation/uniformtypeidentifiers/defining-file-and-data-types-for-your-app) |
| Linux | `share/applications/<id>.desktop` | [Desktop Entry](https://specifications.freedesktop.org/desktop-entry/latest/) |
| Linux | `share/metainfo/<id>.metainfo.xml` | [AppStream](https://www.freedesktop.org/software/appstream/docs/chap-Metadata.html) |
| Linux | `share/mime/packages/<id>.xml`, for media types of the `x-` and `vnd.` trees. | [Shared MIME info](https://specifications.freedesktop.org/shared-mime-info/latest/) |

The build installs nothing. The files under `share/` and the `.reg` file are copied beside the program for your installer or package to put in place.

`appstreamcli validate` warns that the metainfo names no home page, which this file has no member for. `permissions` change only the macOS reasons: Windows and unpackaged Linux apps have no build-time place to declare them.

## The app class

Name a class in `class` and write its other half:

```json
{ "name": "Example", "id": "org.example.app", "version": "1.0.0", "class": "Example.App", "mainLayout": "Views/MainView.ui.json" }
```

```csharp
namespace Example;

public sealed partial class App
{
    private IDisposable? _bindings;

    partial void ViewCreated(MainView view) => _bindings = view.Bind(new MainViewModel());

    partial void Closed() => _bindings?.Dispose();
}
```

```csharp
new Example.App().Run();
```

The written half has:

- the constants `Id`, `Name`, `Version`, `Publisher`, `Description`, `Copyright` and `SingleInstance`;
- the lists `Languages`, `LinkSchemes` and `FileExtensions`;
- `Folders`, the app's [saved state](app-state.md) folders;
- `Open()`, which opens the main window on the system the app runs on, and `Run()`, which also runs it until it closes;
- the `Renderer` property, which says which render back end the window asks for (the GPU unless you change it), and the hooks `Starting(ref UiWindowOptions options)`, `OpeningPlatformWindow(preference, ref AccessibleWindow? opened)` to open the platform window your own way (such as `LinuxPlatform.Open` with a chosen window system), `Opened(UiWindow window)` and `Closed()`. `Open(AccessibleWindow)` opens the app in a window the caller gives, which is how a [test drives the whole app](automation.md#drive-the-whole-app);
- with a `mainLayout`, the hook `ViewCreated`. Without one, you must write `private partial IElement CreateContent()`.

The methods need a reference to `HyperPresentation.App` and, in the app head, to the platform package of its system (`HyperPresentation.Platform.Linux`, `.Windows` or `.MacOS`). A portable library without a platform package gets the names and the content factory only. The window takes `name` as its title, `window.width` and `window.height` as its size, and the dark palette for a `dark` theme. `window.minimumWidth` and `window.minimumHeight` are not applied yet, and a `system` theme opens light.

## Diagnostics

| Id | Severity | What it says |
| --- | --- | --- |
| HUI200 | error | The file is not JSON. |
| HUI201 | error | A member nothing reads. |
| HUI202 | error | A value of the wrong kind, or a member written twice. |
| HUI203 | error | A required member is missing. |
| HUI204 | error | A value the systems do not accept. |
| HUI205 | error | Something is named or claimed twice. |
| HUI206 | error | Two settings cannot both hold, or a project has two description files. |
| HUI207 | warning | A setting does nothing. |
| HUI208 | error | `mainLayout` names no layout of the project. |
