# Build controls in code

The build writes fluent methods for every element: the built-in ones, your `IGenerated` classes and the controls your layouts declare. The methods are extension methods that give back the element itself, so a chain makes nothing but the elements.

```csharp
var bindings = new List<IDisposable>();
var page = new Column()
    .Spacing(8)
    .Padding(12)
    .Children(
        new Label().Text("Search"),
        new TextField().BindText(viewModel.Query, viewModel.Query.OnNext, onError, bindings),
        new Button()
            .Text("Go")
            .IsDefault(true)
            .ClickedCommand(viewModel.Search, onError, bindings));
```

| Method | What it does |
| --- | --- |
| `<Property>(value)` | Sets a property. A property that holds a delegate is `With<Property>`, so the plain name still calls it. |
| `Bind<Property>(source, onError, bindings)` | Keeps the property at the source's latest value. |
| `Bind<Property>(source, write, onError, bindings)` | Also writes the user's changes. It is there when the element has a `<Property>Changed` signal. |
| `On<Signal>(handler, onError, bindings)` | Calls the handler for each value of a signal. |
| `<Signal>Command(command, onError, bindings)` | Runs the command for each value and disables the element while it cannot run. Give an `IObservable<ICommand?>` to follow a command that changes. |
| `Children(...)` | Adds children in order. A control with `content` puts them there. A control made of its own parts refuses them, and the build says so. |

Layout settings such as `Grow`, `Dock`, `Width` and `IsVisible` are methods on every element.

A binding lasts until you dispose what it added to `bindings`. The source is followed on the thread that reports it, so observe it on the UI thread first when another thread sends the values.

The build checks what you write as it checks a layout: a constant outside a property's limits (`HUI101`), and a child added twice.

## Your own controls

Methods are written for a project that references the generator, as every project that uses the controls package does. A library's controls come with their methods. Generic and nested classes get none, as `IGenerated` does not support them.
