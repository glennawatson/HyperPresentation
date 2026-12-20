# Let the build write your code

HyperPresentation's own controls and windows use a source generator for the code that is the same each time. The generator is in the `HyperPresentation.Controls` package, so your classes can use it too. There is nothing to install or turn on.

Your class must be `partial`. You write the short half, and the build writes the other half.

| You write | The build writes |
| --- | --- |
| [A `partial` observable](#observables-in-any-class) in any class | The signal behind it, and a method that completes it |
| [A class that lists `IGenerated`](#controls) | A whole control, with an observable for each property |
| [An object you give to a `PropertyGrid`](property-grid.md) | The code that reads and writes its properties |
| [A `*.ui.json` layout](layouts.md) | The view, its bindings and its signals |
| [An `app.ui.json` file](app-description.md) | The class that describes your app |
| [A `partial` `TextPattern`](layouts.md#patterns) | The table that matches the pattern |

Nothing is looked up as the program runs, so it all works with trimming and Native AOT.

## Observables in any class

Declare each thing people can follow as a `partial` property with only a getter:

```csharp
using ReactiveUI.Primitives;

namespace Music;

public sealed partial class Jukebox : IDisposable
{
    public partial IObservable<string> TrackStarted { get; }

    public partial IObservable<RxVoid> Stopped { get; }

    public void Play(string track) => _trackStarted.OnNext(track);

    public void Stop() => _stopped.OnNext(default);

    public void Dispose() => CompleteObservables();
}
```

The class is yours. It needs no base class, interface or attribute from HyperPresentation.

For each property, the build writes a `Signal<T>` from [ReactiveUI.Primitives](https://github.com/reactiveui/Primitives). Its name is the property's, with a small first letter and `_` in front.

| You declare | You publish with |
| --- | --- |
| `TrackStarted` | `_trackStarted.OnNext(track)` |
| `Stopped` | `_stopped.OnNext(default)` |

Use `RxVoid` when there is nothing to say except that it happened.

People who use your class subscribe to the one they want:

```csharp
using Music;
using ReactiveUI.Primitives;

using var jukebox = new Jukebox();
using var titles = jukebox.TrackStarted.SubscribeSafe(track => Console.WriteLine($"Now playing {track}"));

jukebox.Play("Blue in Green");
```

Give each event a property of its own, with a type that says what it carries. Then nobody has to test what kind of event arrived.

### End them with the object

`CompleteObservables` tells every follower that nothing more will come, then lets them go. Call it when your object is disposed. A second call does nothing, and neither does publishing afterwards. So a follower can close your object in the middle of an event, as a "Close" button does.

Publish nothing after that call: a signal that has ended throws.

### Skip work nobody follows

A signal knows whether anybody follows it. Ask first when a value is costly to make:

```csharp
namespace Music;

public sealed partial class Analyser : IDisposable
{
    public partial IObservable<double[]> Spectrum { get; }

    public void Read(ReadOnlySpan<float> sound)
    {
        if (_spectrum.HasObservers)
        {
            _spectrum.OnNext(Measure(sound));
        }
    }

    public void Dispose() => CompleteObservables();

    private static double[] Measure(ReadOnlySpan<float> sound) => [sound.Length];
}
```

### What can declare one

- The property is in a `partial` class. The class can be generic, or inside another `partial` class.
- The type is `IObservable<T>`, for any `T`.
- It has a getter and no setter, and it is not `static`.
- It can be `public`, `internal` or `private`.

To start from a value, or to build one observable from others, write the property's body yourself. The build leaves it alone.

## Controls

List `IGenerated` on a class, and the build makes it a control. A control's observables are declared the same way, and they end by themselves when the control is disposed:

```csharp
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace Music;

public sealed partial class TrackRow : IGenerated, IHorizontal, IComposedControl
{
    private readonly Label _title = new() { Grow = 1 };
    private readonly Button _play = new() { Text = "Play" };

    public TrackRow()
    {
        Add(_title);
        Add(_play);
        _ = _play.Clicked.SubscribeSafe(_ => _chosen.OnNext(Title));
    }

    public partial IObservable<string> Chosen { get; }

    public string Title
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                _title.Text = value;
            }
        }
    } = string.Empty;
}
```

The build also writes `WhenTitleChanged`, because `Title` can change, and the methods that let people build the control in C#:

```csharp
using HyperPresentation.Controls.Elements;
using Music;
using ReactiveUI.Primitives;

using var row = new TrackRow { Title = "So What" };
using var titles = row.WhenTitleChanged.SubscribeSafe(title => Console.WriteLine(title));
using var chosen = row.Chosen.SubscribeSafe(title => Console.WriteLine($"Play {title}"));
```

A layout uses it by its full name. You register nothing:

```json
{ "type": "Music.TrackRow", "title": { "bind": "Title" }, "chosen": "Play" }
```

[Your own controls](custom-controls.md) has the rest: parts, named places, two-way values and limits.

## Controls in a library

Put your controls in a class library that uses the `HyperPresentation.Controls` package, and share it as any other. The apps that use it get the finished controls, their layout support and their C# methods.

## Who gets the generator

The generator and its analyzers are inside the `HyperPresentation.Controls` package, so one reference is enough:

```xml
<PackageReference Include="HyperPresentation.Controls" Version="8.0.0" />
```

`HyperPresentation.App` and the platform packages bring `HyperPresentation.Controls` with them, so a project that references only one of those gets the generator too.

It also spreads. An app that uses your library gets the generator through it, whether it uses the library as a project or as a package. That is what you want for a library of controls.

### Keep it to one project

If only your own project needs HyperPresentation, such as a tool or a test project, make the reference private:

```xml
<PackageReference Include="HyperPresentation.Controls" Version="8.0.0" PrivateAssets="all" />
```

Nothing of the package then reaches the projects that use yours. That includes the controls themselves, so do not do this in a library whose users also need the controls.

`PrivateAssets="analyzers"` and `ExcludeAssets="analyzers"` look like they would stop only the generator. They do not: the .NET SDK still hands the analyzers of every package it restores to the compiler.

### Use the controls without the generator

To keep the controls and stop the generator and its analyzers in one project, add this to that project's file:

```xml
<Target Name="RemoveHyperPresentationAnalyzers" BeforeTargets="CoreCompile">
  <ItemGroup>
    <Analyzer Remove="@(Analyzer)" Condition="$([System.String]::Copy('%(Filename)').StartsWith('HyperPresentation.Controls.'))" />
  </ItemGroup>
</Target>
```

The project's layouts and `partial` observables are then not written.

## See what was written

Your editor shows the written files under the project's analyzers. To keep them as files, add this to the project:

```xml
<PropertyGroup>
  <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
</PropertyGroup>
```

They are then in `obj`, in a folder named after the generator.

## When something is wrong

The same package holds analyzers. They check your layouts, your `app.ui.json` and the C# that uses the controls, and report each problem at its place as you type. The generator itself reports nothing.

A layout with an error still gets its class, with nothing in it, so the problem in the layout is always shown. Code that uses the view's elements or its `Bind` method shows errors too, until you fix the layout. [Layouts](layouts.md) lists every problem and what it means.

## See also

- [Your own controls](custom-controls.md)
- [Follow a control's properties](property-changes.md)
- [Follow a window's events](window-events.md)
