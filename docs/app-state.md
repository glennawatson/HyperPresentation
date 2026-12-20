# Saved app state

`HyperPresentation.App.State` keeps what an app remembers between runs. JSON is read and written through generated type information, so it works with trimming and Native AOT.

## Where it goes

`PlatformHost.FoldersFor(id)` (`App.Folders` in a generated app class) gives two folders: `Settings` for what a person chose, and `State` for what belongs to this computer.

| System | `Settings` | `State` | Specification |
| --- | --- | --- | --- |
| Linux | `$XDG_CONFIG_HOME/<id>`, else `~/.config/<id>` | `$XDG_STATE_HOME/<id>`, else `~/.local/state/<id>` | [XDG base directories](https://specifications.freedesktop.org/basedir-spec/latest/) |
| Windows | `%APPDATA%\<id>` | `%LOCALAPPDATA%\<id>` | [Known folders](https://learn.microsoft.com/windows/win32/shell/knownfolderid) |
| macOS | `~/Library/Application Support/<id>` | the same | [File system guide](https://developer.apple.com/library/archive/documentation/FileManagement/Conceptual/FileSystemProgrammingGuide/MacOSXDirectories/MacOSXDirectories.html) |

## Typed settings

```csharp
public sealed record Settings(string Theme);

[JsonSerializable(typeof(Settings))]
public sealed partial class SettingsJson : JsonSerializerContext;

var file = Path.Combine(App.Folders.Settings, "settings.json");
var settings = await AppStateFile.ReadAsync(file, SettingsJson.Default.Settings, cancellationToken) ?? new("system");
await AppStateFile.WriteAsync(file, settings, SettingsJson.Default.Settings, cancellationToken);
```

`ReadAsync` gives nothing for a file that is missing or damaged. `WriteAsync` replaces the file in one step, so a crash leaves the old value or the new one.

## Window placement

```csharp
var folder = App.Folders.State;
var placementFile = Path.Combine(folder, "window.json");
var placement = await AppStateFile.ReadAsync(placementFile, AppStateJson.Default.WindowPlacement, cancellationToken) ?? WindowPlacement.Unknown;

placement.Restore(window.Platform);
// Before the window closes:
placement = WindowPlacement.Of(window.Platform, placement);
await AppStateFile.WriteAsync(placementFile, placement, AppStateJson.Default.WindowPlacement, cancellationToken);
```

A placement holds the size and whether the window was maximized. It does not hold the position: a window cannot be moved through `IPlatformWindow`, and Wayland lets no app place its own. Where the system does not let an app size its window, `Restore` leaves the size alone.

## One sidebar width everywhere

Bind a split view's `fixedPaneSize` to one property. Every tab or window that binds it then has the same sidebar, whatever its own width, and you can save the number with your settings.

```json
{ "type": "SplitView", "fixedPane": "first", "position": 0.25,
  "fixedPaneSize": { "bind": "Panel.Width", "mode": "twoWay" },
  "children": [ { "type": "Column" }, { "type": "Column" } ] }
```

Start with `double.NaN`. The width then comes from `position` until the person drags the divider. The size is in units of the display scale, so it looks the same on every screen.

## Recent files

`RecentFiles.Add(files, path, limit, comparison)` puts a file first, once. `RecentFiles.Remove` takes one off. Pass `PlatformHost.PathComparison` as the comparison. Save the list with `AppStateJson.Default.StringArray`.
