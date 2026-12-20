# Change how an app looks

You can change the look at three levels. Use the first one that does the job.

| You want to | Use |
| --- | --- |
| Follow the person's desktop, or pick light, dark or high contrast | [`theme`](#pick-a-theme) |
| Give the whole app your colours, room and text size | [`themes`, `density` and `textSize`](#give-the-app-its-own-colours) |
| Make one control, or everything in one panel, look different | [`style`](#style-one-control) |

Controls come with flat bars, small corners and no frame on a tool button until it is pointed at. You do not need to set anything for that.

## Pick a theme

Set `theme` in `app.ui.json`:

```json
{ "name": "Notes", "id": "org.example.notes", "theme": "system" }
```

| Theme | What it is |
| --- | --- |
| `system` | The colours the person chose for their desktop, or light or dark. |
| `light`, `dark` | The calm built-in colours. |
| `highContrast`, `highContrastDark` | Text reads at 7 to 1 or better. |

Start with `system`, and let people choose another in your settings. Change it while the app runs with `Restyle`:

```csharp
window.Restyle(window.Options with { Palette = App.Themes.For(ThemeKind.Dark) });
```

`App` is the class the build writes from `app.ui.json`. See [the app class](app-description.md#the-app-class).

## Give the app its own colours

`themes` in `app.ui.json` changes the built-in themes. Give only what differs. Each theme is changed on its own, so a colour that reads well on white does not end up on black.

```json
{
  "name": "Notes",
  "id": "org.example.notes",
  "class": "Notes.App",
  "mainLayout": "MainView.ui.json",
  "theme": "system",
  "density": "compact",
  "textSize": 10,
  "themes": {
    "light": {
      "accent": "#1D6FA5",
      "header": { "background": "#E9ECEF" },
      "tones": { "create": "#1E7F43", "remove": "#B3261E" },
      "styles": { "quiet": { "background": "#F4F5F7" }, "careful": { "accent": "#B3261E" } }
    },
    "dark": {
      "accent": "#5AA9DB",
      "tones": { "create": "#6CC58B", "remove": "#F2938C" },
      "styles": { "quiet": { "background": "#26292D" }, "careful": { "accent": "#F2938C" } }
    }
  }
}
```

| Member | What it changes |
| --- | --- |
| `accent` | Checked, focused, pointed at and chosen parts. |
| `window` | Window backgrounds and labels. |
| `button` | Buttons and combo boxes. |
| `view` | Text fields, lists and other places that hold content. |
| `header` | Menu bars, tool bars, status bars and tab strips. |
| `selection` | Chosen rows and text. |
| `tooltip` | Tool tips. |
| `tones` | The colours of [icons](#colour-the-icons), by a name you choose. |
| `styles` | The [styles](#style-one-control) elements can name. |

The parts from `window` to `tooltip` each take a `background` and a `foreground`. A colour is `#RRGGBB` or `#AARRGGBB`.

With `theme` set to `system`, colours from the person's own desktop scheme are kept. Your tones and styles are still added.

### Room and text size

`density` is `compact`, the size of a desktop tool, or `comfortable`, with more room around each control. `textSize` is in points, from 8 to 28. Both change the size of every control, so the layout moves.

In C#:

```csharp
window.Restyle(window.Options with { Density = ControlDensity.Comfortable, TextPoints = 13 });
```

Offer both in your settings. Larger text helps people with low vision. Some people find a dense window tiring, and others lose their place when things are far apart.

## Colour the icons

An SVG icon is drawn in the text colour. Give it a `tone` to draw it in a colour of the theme. A tone is only a name, and you choose what it means.

```json
{
  "class": "Notes.Views.NoteBar",
  "viewModel": "Notes.NoteBarModel",
  "icons": {
    "new": { "file": "Icons/new.svg", "tone": "create" },
    "delete": { "file": "Icons/delete.svg", "tone": "remove" }
  },
  "root": { "type": "ToolBar", "children": [
    { "type": "ToolButton", "text": "New", "iconName": "new", "clicked": "Create" },
    { "type": "ToolButton", "text": "Delete", "iconName": "delete", "clicked": "Delete" }
  ] }
}
```

```csharp
namespace Notes;

public sealed class NoteBarModel
{
    public void Create() { }

    public void Delete() { }
}
```

An icon keeps the text colour when the theme has no colour for its tone, and when its control is disabled. A picture such as a PNG always keeps its own colours. So does an SVG with `"tint": false`.

Never let colour carry the meaning alone. Keep the label, or give the button a `toolTip`.

## Style one control

Any element takes a `style`, which names one of the theme's `styles`. It applies to the element and everything in it. A style inside another adds to it.

```json
{
  "class": "Notes.Views.DeleteView",
  "viewModel": "Notes.NoteBarModel",
  "root": { "type": "Column", "style": "quiet", "children": [
    { "type": "Label", "text": "This note will be deleted." },
    { "type": "Button", "text": "Delete", "style": "careful", "clicked": "Delete" }
  ] }
}
```

| Member | What it changes |
| --- | --- |
| `background` | The background of every surface. |
| `foreground` | Text, and icons without a tone. |
| `accent` | Checked, focused, pointed at and chosen parts. Text on it is kept readable for you. |
| `radius` | The corners, from 0 for square. |

A style never changes a control's size, so setting one moves nothing. Bind `style` to change it while the app runs: `"style": { "bind": "Mood" }`. An element whose style the theme does not have is drawn as the theme draws it.

## In C#

Everything above has a C# form. `ThemeSet` holds the changes to the themes, and the window's options take it:

```csharp
var themes = ThemeSet.BuiltIn.With(
    ThemeKind.Light,
    new ThemeColors
    {
        Accent = 0xFF1D6FA5,
        Tones = IconTones.Of([new("create", 0xFF1E7F43)]),
        Styles = ControlStyles.Of([new("careful", new ControlStyle { Accent = 0xFFB3261E })]),
    });
var options = new UiWindowOptions("Notes", 900, 600)
{
    Themes = themes,
    Palette = themes.For(ThemeKind.Light),
    Density = ControlDensity.Compact,
};
var delete = new Button { Text = "Delete", Style = "careful" };
```

### Make a colour from other numbers

Every colour in C# is one number, `0xAARRGGBB`. `Argb`, in the `HyperCodecs.Imaging` namespace that comes with HyperPresentation, makes it from the numbers design tools and graphics code use:

```csharp
var blue = Argb.FromRgb(0.11F, 0.44F, 0.65F);
var seeThrough = Argb.FromRgba(0.11F, 0.44F, 0.65F, 0.5F);
var green = Argb.FromHsl(140, 0.6F, 0.3F);
var shade = Argb.FromHsva(140, 0.6F, 0.3F, 0.5F);
```

| You have | Use | To read it back |
| --- | --- | --- |
| Red, green, blue and alpha from 0 to 1 | `FromRgb`, `FromRgba` | `ToRgba` |
| Red, green, blue and alpha from 0 to 255 | `FromBytes` | |
| Hue, saturation and value, also called HSB | `FromHsv`, `FromHsva` | `ToHsv` |
| Hue, saturation and lightness, as in CSS | `FromHsl`, `FromHsla` | `ToHsl` |

A hue is in degrees. Saturation, value, lightness and alpha go from 0 to 1, so divide a percentage by 100. A number outside its range is kept within it. `FromRgb` and `FromRgba` also take a `Vector3` or `Vector4`.

## Related pages

- [Describe your app](app-description.md): every member of `app.ui.json`.
- [Layouts](layouts.md#icons): how icons are baked.
- [Accessibility](accessibility.md): names, hints and contrast.
