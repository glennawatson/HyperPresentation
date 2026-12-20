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
using System.ComponentModel;

namespace Acme.Controls;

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
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace Acme.Controls;

public sealed partial class LevelPicker : IGenerated, IHorizontal, IComposedControl
{
    private readonly Label _caption = new();
    private readonly Slider _slider = new() { Maximum = 10, Grow = 1 };

    public LevelPicker()
    {
        Add(_caption);
        Add(_slider);
        _ = _slider.ValueChanged.SubscribeSafe(Choose);
    }

    public partial IObservable<int> LevelChanged { get; }

    [Required]
    [Localizable(true)]
    public string Caption
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                _caption.Text = value;
            }
        }
    } = string.Empty;

    [Range(0, 10)]
    public int Level
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                _slider.Value = value;
            }
        }
    }

    private void Choose(double value)
    {
        Level = (int)value;
        _levelChanged.OnNext(Level);
    }
}
```

Declare each signal as a `partial` property with only a getter, such as `LevelChanged`. The build writes `_levelChanged` behind it, and ends it when the control is disposed. [Your other classes can do this too](source-generator.md#observables-in-any-class).

The parts are disposed for you. If you hold something else, such as a timer, declare `private void Release()` and let it go there. It runs once, when the control is disposed.

The project that declares controls needs the HyperPresentation.Controls package, which brings the build step.

## Tell others when a property changes

The build gives your control three methods. Use one in each setter. It stores the value, and when the value is new it raises `PropertyChanged` and returns `true`.

| Method | Use it when the property changes |
| --- | --- |
| `SetLayout` | The size of the control or where its parts are |
| `SetPaint` | Only how the control looks |
| `SetValue` | Neither |

The build then writes an observable for the property. Here, `picker.WhenLevelChanged` gives the level now and each new one. See [follow a control's properties](property-changes.md).

`LevelChanged` is different: raise it only for what the user does. A layout can then bind `level` two ways.

## Named places for other controls

`children` is one place for elements. A control can have more, such as a header, pages or actions. You register nothing: the build finds each place from the type of a public property.

| Declare | A layout writes | C# writes |
| --- | --- | --- |
| A settable property of an element type, such as `IElement? Header { get; set; }` | One element | `.Header(new Label())` |
| A read-only panel, such as `Column Sections { get; } = new();` | A list of elements | `.Sections(first, second)` |
| A read-only collection of an element type, such as `Collection<WizardPage> Pages { get; } = [];` | A list of elements of that type | `.Pages(first, second)` |

```csharp
using HyperPresentation.Controls.Elements;

namespace Acme.Controls;

public sealed partial class SectionedPage : IGenerated, IComposedControl
{
    private readonly Row _top = new();
    private IElement? _header;

    public SectionedPage()
    {
        Add(_top);
        Add(Sections);
        Add(Actions);
    }

    public IElement? Header
    {
        get => _header;
        set => Panels.Swap(_top, ref _header, value);
    }

    public Column Sections { get; } = new() { Grow = 1 };

    public Row Actions { get; } = new();
}
```

```json
{
  "class": "Acme.Views.SoundView",
  "root": { "type": "Acme.Controls.SectionedPage",
    "header": { "type": "Label", "kind": "heading", "text": "Sound" },
    "sections": [ { "type": "Label", "text": "Volume" }, { "type": "Slider", "accessibleName": "Volume" } ],
    "actions": [ { "type": "Button", "text": "Done", "isDefault": true } ] }
}
```

`Panels.Swap` takes the old element out and puts the new one in its place.

A panel you put in the tree is the simplest choice: it draws and disposes what it holds. A plain collection only keeps the elements. Your control must put them in its tree itself, and they are added after the control is made, so use a collection that tells you of changes.

An element of the wrong type fails the build at its line in the layout.

In a control written as a layout, every panel with a `name` is a place. `content` picks the one that `children` fills.

## What names and attributes mean

The build works from your class alone. These names and framework attributes tell it more:

| In your class | What it does |
| --- | --- |
| `IObservable<T>` property | A signal that layouts wire to a method or a command, and C# handles with `On<Name>`. |
| `<Property>Changed` signal beside a property | Lets the property bind two ways. Send only the changes the person makes. |
| `Release()` | Runs once when the control is disposed. |
| `IconName` property | Layouts can give the control an `iconSource`. |
| `ITextRows`, `ICellRows`, `ITileRows`, `ITreeRows`, `IActivatableRows`, `IExpandableRows` | Layouts can fill the control with `itemList` or `itemTree`, and open its rows. |
| `IEndRows`, `ILazyTreeRows` | [Lazy sources](lists-and-data.md#long-slow-and-endless-lists) load more as the person nears the end, or opens a branch. Give `EndWatch` a new `EndWatch()`. |
| `[Localizable(true)]` | Text people read, so a layout's translation reaches it. |
| `[Required]` | A layout must give it, and not an empty text. |
| `[Range]`, `[StringLength]`, `[MinLength]`, `[MaxLength]`, `[Length]`, `[AllowedValues]`, `[DeniedValues]`, `[RegularExpression]`, `[EmailAddress]`, `[Url]`, `[Phone]` | Wrong values in a layout, and wrong constants in C#, fail the build. |
| `[Browsable(false)]` | A public property that is for code only. It is left out of the members layouts are offered. |
| `[Obsolete]` | The C# compiler's own warning, in layouts too. No fluent method is written. |

The attributes come from `System.ComponentModel` and `System.ComponentModel.DataAnnotations`. The same ones work on a WinForms or WPF control.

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
