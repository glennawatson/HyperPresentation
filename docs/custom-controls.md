# Your own controls

You can build controls from HyperPresentation's and use them in `*.ui.json` layouts like built-in ones. You register nothing. There are two ways to write one:

- [in a layout](#write-a-control-in-a-layout), with no code, or
- [in C#](#write-a-control-in-c).

## Write a control in a layout

A layout with a `control` member declares a control instead of a view. Put `control` after `class` and before `root`.

```json
{
  "class": "Acme.Controls.SearchBox",
  "control": {
    "properties": {
      "caption": { "type": "string", "required": true, "localizable": true },
      "text": "string",
      "limit": { "type": "int", "default": 20 },
      "submit": "command"
    },
    "services": { "history": "Acme.ISearchHistory" },
    "signals": { "searched": "string", "cleared": {} },
    "content": "results"
  },
  "root": { "type": "Column", "children": [
    { "type": "Label", "text": { "bind": "Caption" } },
    { "type": "TextField", "text": { "bind": "Text", "mode": "twoWay" }, "textChanged": "RaiseSearched" },
    { "type": "Button", "text": "Clear", "clicked": "RaiseCleared" },
    { "type": "Button", "text": "Go", "clicked": { "command": "Submit" } },
    { "type": "Column", "name": "results" }
  ] }
}
```

Use it by its full name, in the same project or one that references it:

```json
{ "type": "Acme.Controls.SearchBox", "caption": "Find",
  "text": { "bind": "Query", "mode": "twoWay" }, "searched": "Search",
  "history": { "bind": "History" },
  "children": [ { "type": "Label", "text": "Nothing yet" } ] }
```

The control's own layout binds to the control. It reaches the declared members, and anything you add in your half of the class.

| Member | What it gives |
| --- | --- |
| `properties` | A settable property and a `<Name>Changed` signal, so a layout can bind it two ways. A type is a C# keyword (`string`, `bool`, `int`, `long`, `float`, `double`, `decimal`, `object`), `command` for an `ICommand`, or a type's full name. It may end in `?` or `[]`. |
| `services` | A required property, and a constructor that takes every service. A layout gives a service by binding it. |
| `signals` | An `IObservable<T>` and a `Raise<Name>` method, which the control's layout or your code calls. `{}` means the signal carries nothing. |
| `content` | The named element that takes a layout's `children`. Without it the control takes none. |

The class is `public partial`, so you can add members in a C# file of the same name. Write generic types there too: `control` does not name them. The layout reaches them, the private ones included.

Another source generator, such as ReactiveUI.Binding with its `WhenChanged`, reads your project without what this build writes. For it to see a declared property, declare the property and the interface in your half; the build writes the property's body:

```csharp
public partial class SearchBox : INotifyPropertyChanged
{
    public partial string Text { get; set; }
}
```

Name the type as `control` does, `public`. Without `INotifyPropertyChanged` on your half, the other generator takes the property as one that never changes.

The build refuses a wrong declaration (`HUI105`) and a control that holds itself (`HUI106`).

A control with `content` takes `children`, but not `itemViews` or `contentView`. In C#, add to the content part (`box.Results.Add(...)`), not to the control.

## Write a control in C#

A control is a `sealed partial` class in a namespace, with a public constructor that takes nothing. It lists `IGenerated`, and the build writes its element members (`Name`, `IsVisible`, `Width`, `ToolTip` and the rest). Do not derive from another control; add the ones you need as parts.

| List beside `IGenerated` | What you get |
| --- | --- |
| `IPanel` | A container. Its parts run down, and a layout adds its own `children` after them. |
| `IHorizontal` | A container whose parts run across. |
| `IComposedControl`, with or without `IHorizontal` | A single control made of parts. A layout cannot give it `children`, `itemViews` or `contentView`. |

```csharp
public sealed partial class LevelPicker : IGenerated, IHorizontal, IComposedControl
{
    private readonly Signal<int> _levelChanged = new();
    private readonly Label _caption = new();
    private readonly Meter _meter = new() { Maximum = 10, Grow = 1 };

    public LevelPicker()
    {
        Add(_caption);
        Add(_meter);
    }

    [Required]
    [Localizable(true)]
    public string Caption
    {
        get => _caption.Text;
        set => _caption.Text = value;
    }

    [Range(0, 10)]
    public int Level
    {
        get => (int)_meter.Value;
        set => _meter.Value = value;
    }

    public IObservable<int> LevelChanged => _levelChanged;

    private void Release() => _levelChanged.Dispose();
}
```

`Release`, when you declare it, runs once when the control is disposed. The parts are disposed for you.

The project that declares controls needs the HyperPresentation.Controls package, which brings the build step.

## Use it in a layout

Name the type with its namespace.

```json
{ "type": "Acme.Controls.LevelPicker", "name": "volume", "caption": "Volume",
  "level": { "bind": "Volume", "mode": "twoWay" }, "width": 240 }
```

## What works

- **Properties.** Every public settable or `init` property, with the same value forms as built-in elements.
- **Bindings.** One way, one time and two way. For two way, add an `IObservable<T>` named `<Property>Changed` that reports only the user's changes.
- **Signals.** Any public `IObservable<T>` can be wired to a method or a command.
- **Validation.** The `System.ComponentModel.DataAnnotations` attributes on your properties and parameters are checked in layouts and on C# constants. See [layouts](layouts.md).
- **Accessibility.** Screen readers and the keyboard reach the parts, so give each part its text or `AccessibleName`. Mark words people see with `[Localizable(true)]`.
- **Diagnostics.** Unknown members, wrong values and missing required members are reported as for built-in elements.

## Limits

- The class must be in a namespace, and cannot be generic or abstract.
- The editor's JSON schema does not list your controls' members. It accepts any member on a dotted type name, and the build reports mistakes.
- A control draws through its parts. For drawing of your own, add a `Canvas` part and give it content.
- Built-in code that looks for one particular element type, such as a radio group moving between `RadioButton`s, does not treat your control as that type.
