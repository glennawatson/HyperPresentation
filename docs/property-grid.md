# Show an object's settings

A `PropertyGrid` lists the properties of an object, each with an editor beside its name. Give it your object, and it does the rest.

## Give it an object

```csharp
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Reader;

public sealed class ReaderSettings
{
    public string Title { get; set; } = "Guide";

    [Category("Reading")]
    [Description("How large the words are.")]
    [Range(6, 48)]
    public double FontSize { get; set; } = 12;

    [Category("Reading")]
    [DisplayName("Reading ruler")]
    public bool Ruler { get; set; }

    public DateOnly? Due { get; set; }
}
```

```csharp
var grid = new PropertyGrid { Target = new ReaderSettings() };
```

In a layout, bind `target`:

```json
{ "type": "PropertyGrid", "target": { "bind": "Settings", "mode": "oneTime" } }
```

Edits are written to the object as its own types. `Edited` names each property after the user changes it:

```csharp
using var watch = grid.Edited.SubscribeSafe(property => Console.WriteLine($"{property.Name} changed"));
```

If the object is an `INotifyPropertyChanged`, the grid follows the changes your code makes too.

Nothing is looked up as the program runs. The build sees which types you give to a `Target` and writes the code that reads and writes them, so it works with trimming and Native AOT.

## Say how a property is shown

Use the standard .NET attributes.

| Attribute | What it does |
| --- | --- |
| `DisplayName`, or `Display(Name = …)` | The name. Without it, `FontSize` is shown as "Font size". |
| `Category`, or `Display(GroupName = …)` | The heading it is under |
| `Description`, or `Display(Description = …)` | The tool tip, which a screen reader reads too |
| `Display(Order = …)` | Its place. Properties with an order under 10000 come first. |
| `Display(ResourceType = …)` | Takes the texts from a class of translated texts |
| `Range` | The smallest and largest number |
| `StringLength`, `MaxLength`, `Length` | The longest text |
| `AllowedValues` | A list of values to choose from |
| `DataType(DataType.MultilineText)` | A text field of several lines |
| `DataType(DataType.Password)`, `PasswordPropertyText(true)` | A text field that shows dots |
| `ReadOnly(true)`, `Editable(false)` | Shows the value, and does not let the user change it |
| `Browsable(false)`, `Display(AutoGenerateField = false)` | Leaves it out |
| `Editor(typeof(X), typeof(IPropertyEditor<T>))` | Uses your own editor |

A property without a public setter is shown, but cannot be changed.

## The editors it comes with

| Type of property | Editor |
| --- | --- |
| `string` | A text field |
| `bool` | A switch |
| `int`, `double` and the other numbers a `double` can hold | A number box |
| An enum | A list of its members. `Display(Name = …)` or `Description` on a member gives its text. |
| `DateOnly`, `TimeOnly` | A date or time picker |
| `long`, `decimal`, `Guid`, `TimeSpan` and any other value type that is an `IParsable<T>` | A text field that takes only what can be read |
| A type with `?`, such as `int?` | The same, and it can be empty |
| Anything else | Its text, which cannot be changed |

## Write your own editor

An editor makes a control for one value. `Link` joins the two: the first part shows a value, and the second gives what the user chooses.

```csharp
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.PropertyEditing;

namespace Reader;

public sealed class StarsEditor : IPropertyEditor<int>
{
    public IElement Create(PropertySlot<int> slot)
    {
        var stars = new Rating { Maximum = (int)slot.Property.Maximum };
        slot.Link(value => stars.Value = value, stars.ValueChanged);
        return stars;
    }
}
```

`slot.Property` has the name, the limits and the rest of what the attributes say.

Use your editor in one of three ways.

On one property, with the standard attribute:

```csharp
[Editor(typeof(StarsEditor), typeof(IPropertyEditor<int>))]
[Range(0, 5)]
public int Stars { get; set; }
```

For every property of a type, or for one property by its name, with the grid's `Editors`:

```csharp
var grid = new PropertyGrid
{
    Target = settings,
    Editors = new PropertyEditorSet()
        .Add<Colour>(new ColourEditor())
        .Add("Stars", new StarsEditor()),
};
```

With a function, when a class is too much:

```csharp
new PropertyEditorSet().Add<double>(static slot =>
{
    var slider = new Slider { Minimum = slot.Property.Minimum, Maximum = slot.Property.Maximum };
    slot.Link(value => slider.Value = value, slider.ValueChanged);
    return slider;
});
```

The grid looks for an editor by name first, then by type, then on the property itself.

## When the build cannot see the type

The build knows a type when your code or layout gives the grid a value of that type, or of a type or interface it derives from in the same project. It does not know one held as `object`, or a type of another project given as its base type. The grid is then empty and the log says which type is missing. Register its properties once, as the program starts:

```csharp
PropertySources.Register<Device>(static device =>
[
    new PropertyItem<string>("Name", () => device.Name, value => device.Name = value, PropertyEditors.Text),
    new PropertyItem<int>("Port", () => device.Port, null, new NumberPropertyEditor<int>()) { Category = "Network" },
]);
```

A property with `null` in place of the writer cannot be changed.

You can also set `Properties` to a list of these, to show values that belong to no object.

Another source generator's properties are not seen unless you declare them. With ReactiveUI.SourceGenerators, put `[Reactive]` on a `partial` property, not on a field.
