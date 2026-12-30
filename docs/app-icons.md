# App icons

Name one picture in your app's [`app.ui.json`](app-description.md). The build makes the icon files each system asks for and the windows use them.

```json
{ "name": "Example", "id": "org.example.app", "version": "1.0.0", "icon": "Assets/app.svg" }
```

The app's `id` names the installed files, `name` is the name in menus, and `linux.program` is the program the Linux desktop entry starts.

Use an SVG, or a square picture of at least 1024 pixels. A smaller picture is scaled up without smoothing. `currentColor` in an SVG is drawn black.

On Linux, the build records the app's `id` in the program, and `LinuxPlatform.Open(preference)` reads it, so the code does not repeat it. Without an `app.ui.json` the id is the assembly name. The window takes the id as its Wayland app id or its X11 `WM_CLASS`. The desktop entry names it in `StartupWMClass`. The desktop finds the entry and theme icon by it.

If you pass an id to `LinuxPlatform.Open` yourself, make it the same as the `id` in `app.ui.json`.

## macOS app bundle

With an `app.ui.json`, the build puts the app and its icon in an app bundle. The layout and keys follow Apple's [bundle structure](https://developer.apple.com/library/archive/documentation/CoreFoundation/Conceptual/CFBundles/BundleTypes/BundleTypes.html) and [property list keys](https://developer.apple.com/documentation/bundleresources/information-property-list).

The HyperPresentation build writes the bundle, after build and after publish, for a project with the `MacOS` bake platform (any app that references `HyperPresentation.App` or `HyperPresentation.Platform.MacOS`) when:

- the runtime identifier starts with `osx-`, on any system, or
- the build runs on a Mac and names no runtime identifier.

The .NET SDK signs the program ad hoc on every system, which Apple silicon needs to start it. The build does not sign the bundle. Signing and notarizing it for release is left to the release pipeline.

The bundle is `<name>.app`, named by `macos.name` or `name`, beside the program:

```
Example.app/Contents/Info.plist
Example.app/Contents/MacOS/        the program, and every file the .NET host reads from its folder
Example.app/Contents/Frameworks/   the dynamic libraries (.dylib), linked from Contents/MacOS
Example.app/Contents/Resources/    <id>.icns, and folders that codesign cannot sign as code
```

- Libraries for other systems, such as `runtimes/win`, are left out.
- A `.dylib` goes to `Contents/Frameworks`, where [Apple has dynamic libraries](https://developer.apple.com/documentation/bundleresources/placing-content-in-a-bundle), with a link to it where the .NET host looks, at the same path in `Contents/MacOS`. A library in a folder with a dot in its name stays in the program's folder, as `codesign` would take that folder for a bundle.
- The managed assemblies, `.deps.json` and `.runtimeconfig.json` files stay in `Contents/MacOS`. The host reads them only from the program's folder. They are not Mach-O code, which is what signing and notarization are about, so they are not moved to `Contents/Resources`. A folder of other data goes to `Contents/Resources` only when it holds a dot in a name, as below, because the program finds its data beside its own file.
- `codesign` refuses a folder in `Contents/MacOS` with a dot in its name. Such a folder goes to `Contents/Resources`, with a link to it from `Contents/MacOS`. A build on Windows needs the right to make links for this; one with a runtime identifier has no such folders of its own.

- `dotnet run` starts the program beside the bundle, not the bundle. Open the `.app` to test what needs a bundle.
- The oldest macOS is 26.0 unless `macos.minimumSystemVersion` names a later one. Intel Macs are not supported: an `osx-x64` build stops with error `HPMAC001`.
- The bundle identifier is `macos.bundleIdentifier`, or the app's `id`.
- The version is the first three numbers of `version`.
- A bundle written on Linux or Windows has no bundle signature, only the program's. A bundle written on Windows does not keep the program's permission to run.

A library project gets no app icon and reads no `app.ui.json`.

## Windows

The build writes an `.ico` with 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96 and 256 pixel images and sets `ApplicationIcon`, so the compiler puts it in the executable. An `ApplicationIcon` you set yourself wins. Windows show the executable's icon.

The 256 pixel image is a PNG. Smaller ones are 32 bit bitmaps.

- [ICO file layout](https://learn.microsoft.com/previous-versions/ms997538(v=msdn.10))
- [Icon sizes](https://learn.microsoft.com/windows/apps/design/iconography/app-icon-construction)
- [PNG images in icons](https://devblogs.microsoft.com/oldnewthing/20101022-00/?p=12473)

## macOS

The build writes `<app id>.icns` beside the program. In an app bundle, copy it to `Contents/Resources` and name it in `CFBundleIconFile` in `Info.plist`. The build does not make the bundle. A program run outside a bundle sets its Dock icon itself.

- [Icon sizes](https://developer.apple.com/library/archive/documentation/GraphicsAnimation/Conceptual/HighResolutionOSX/Optimizing/Optimizing.html)
- [`CFBundleIconFile`](https://developer.apple.com/library/archive/documentation/General/Reference/InfoPlistKeyReference/Articles/CoreFoundationKeys.html)

Apple publishes no specification of the `.icns` file. None of the macOS behaviour has been run on a Mac: not AppKit reading the file, not the Dock, not Finder.

## Linux

The build puts these beside the program, laid out as they are installed:

```text
share/applications/<app id>.desktop
share/icons/hicolor/<size>x<size>/apps/<app id>.png
share/icons/hicolor/scalable/apps/<app id>.svg
```

Copy `share` into `/usr/share`, `/usr/local/share` or `~/.local/share` when you package or install the app. The SVG is written only for an SVG source.

A window also carries its icon: `_NET_WM_ICON` on X11, and `xdg_toplevel_icon_v1` on a Wayland compositor that offers it.

- [Icon Theme Specification](https://specifications.freedesktop.org/icon-theme/latest/)
- [Desktop Entry Specification](https://specifications.freedesktop.org/desktop-entry/latest/)
- [`_NET_WM_ICON`](https://specifications.freedesktop.org/wm/latest/ar01s05.html)
- [`xdg-toplevel-icon-v1`](https://wayland.app/protocols/xdg-toplevel-icon-v1)

## Browser

For a browser head the build writes the icons a page is asked for into the web root, with the web app manifest that names two of
them:

```text
favicon.ico
apple-touch-icon.png
icons/icon-192.png
icons/icon-512.png
icon.svg
manifest.webmanifest
```

`favicon.ico` holds the same images as the Windows icon. The SVG is written only for an SVG source. See
[running in a browser](browser.md#icons-and-the-web-manifest) for the links the page needs.

- [Web Application Manifest](https://www.w3.org/TR/appmanifest/)
- [`rel="icon"`](https://html.spec.whatwg.org/multipage/links.html#rel-icon)

Whether a phone offers to install the page, and which of the icons it then shows, has not been run on a phone.
