# Follow a control's properties

Every control tells you when its properties change. You can follow one property, or all of them.

## Follow one property

A property has an observable named `When<Property>Changed`. It gives the value the property has now, then each new one.

```csharp
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

var volume = new Slider { Maximum = 100, Value = 40 };

using var watch = volume.WhenValueChanged.SubscribeSafe(value => Console.WriteLine($"The volume is {value}"));
```

This prints 40 straight away, then each value after it.

The observables are typed: `WhenValueChanged` of a slider is an `IObservable<double>`, and `WhenTextChanged` of a label is an `IObservable<string>`. What every control has is there too, such as `WhenIsVisibleChanged`, `WhenIsEnabledChanged` and `WhenToolTipChanged`.

A property that never changes has none.

## Which one to use

Some controls also have a signal, such as `ValueChanged`. The two answer different questions.

| Use | It gives | When |
| --- | --- | --- |
| `ValueChanged` | What the user did | Only when a person moves the slider |
| `WhenValueChanged` | What the value is | Now, and each time it changes, whoever changes it |

To save a choice a person makes, use `ValueChanged`. To keep something else in step with the control, use `WhenValueChanged`.

## Follow every property

`WhenAnyPropertyChanged` tells you the name of each property that changes:

```csharp
using var any = volume.WhenAnyPropertyChanged.SubscribeSafe(change => Console.WriteLine(change.PropertyName));
```

Every control is also an `INotifyPropertyChanged`, so a library that follows that interface can follow a control.

## Follow more than one

They are plain observables, so you can join them with the operators of ReactiveUI.Primitives or any other Rx library:

```csharp
using var both = volume.WhenValueChanged
    .CombineLatest(volume.WhenIsEnabledChanged, static (value, isEnabled) => isEnabled ? value : 0)
    .SubscribeSafe(level => player.Level = level);
```

In a layout you rarely need any of this: [bind the property](layouts.md) to your view model instead.

Your own controls get the same observables. See [your own controls](custom-controls.md#tell-others-when-a-property-changes).
