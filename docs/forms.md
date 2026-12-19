# Forms

A form is a set of fields the person fills in. This page shows how to lay one out, send values both ways, and say what is wrong.

## A settings form

A `Grid` of two columns puts each label beside its control and lines the fields up. The label before a field also names it for screen readers.

```json
{
  "class": "Mail.Views.AccountView",
  "viewModel": "Mail.AccountModel",
  "root": { "type": "Column", "padding": 12, "spacing": 8, "children": [
    { "type": "Grid", "columns": 2, "children": [
      { "type": "Label", "text": "Name" },
      { "type": "TextField", "text": { "bind": "Name", "mode": "twoWay" }, "maxLength": 80 },
      { "type": "Label", "text": "Address" },
      { "type": "TextField", "contentPurpose": "email", "text": { "bind": "Address", "mode": "twoWay" }, "error": { "bind": "AddressError" } },
      { "type": "Label", "text": "Check every" },
      { "type": "NumberBox", "minimum": 1, "maximum": 60, "value": { "bind": "Minutes", "mode": "twoWay" } },
      { "type": "Label", "text": "Show pictures" },
      { "type": "Switch", "isOn": { "bind": "ShowPictures", "mode": "twoWay" } }
    ] },
    { "type": "Row", "children": [
      { "type": "Spacer" },
      { "type": "Button", "text": "Save", "isDefault": true, "isEnabled": { "bind": "CanSave" }, "clicked": "Save" }
    ] }
  ] }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Mail;

public sealed class AccountModel
{
    public BehaviorSignal<string> Name { get; } = new(string.Empty);

    public ValidatedText Address { get; } = new();

    public BehaviorSignal<string> AddressError => Address.Error;

    public BehaviorSignal<int> Minutes { get; } = new(5);

    public BehaviorSignal<bool> ShowPictures { get; } = new(false);

    public BehaviorSignal<bool> CanSave => Address.IsValid;

    public void Save() { }
}
```

`"mode": "twoWay"` sends the person's changes back to the view model. Without it the field only shows the value. A field reports only what the person changes, so a value you set never comes back as an echo.

Two-way works with:

- a `Signal<T>`, `BehaviorSignal<T>` or anything else that is both `IObservable<T>` and `IObserver<T>`;
- a property with a setter, such as a ReactiveUI `[Reactive]` property.

## Say what is wrong

A `TextField` shows its `error` under the field, outlines the field, and reads the error to screen readers. An empty `error` means the text is fine.

Check when the person has finished, not on each key. This class checks a text and gives the error and whether it is valid:

```csharp
using ReactiveUI.Primitives.Signals;

namespace Mail;

public sealed class ValidatedText : IObservable<string>, IObserver<string>
{
    private readonly BehaviorSignal<string> _text = new(string.Empty);

    public BehaviorSignal<string> Error { get; } = new(string.Empty);

    public BehaviorSignal<bool> IsValid { get; } = new(false);

    public IDisposable Subscribe(IObserver<string> observer) => _text.Subscribe(observer);

    public void OnNext(string value)
    {
        var valid = value.Contains('@');
        _text.OnNext(value);
        IsValid.OnNext(valid);
        Error.OnNext(valid || value.Length == 0 ? string.Empty : "An address has an @ in it.");
    }

    public void OnError(Exception error) => _text.OnError(error);

    public void OnCompleted() => _text.OnCompleted();
}
```

Write errors that say how to fix the problem. "An address has an @ in it" helps more than "Invalid address".

It is often better to stop a mistake than to report it. A field can refuse characters, keep to a mask or limit its length. See [text field input rules](layouts.md#text-field-input-rules).

## Act on an answer

Wire a signal to a method or a command when something should happen straight away, such as a choice that takes effect at once:

```json
{
  "class": "Mail.Views.ThemeChoice",
  "viewModel": "Mail.ThemeModel",
  "root": { "type": "SegmentedControl", "accessibleName": "Colours", "items": [ "Light", "Dark", "System" ],
    "selectedIndex": { "bind": "Choice" }, "selectedIndexChanged": "Choose" }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Mail;

public sealed class ThemeModel
{
    public BehaviorSignal<int> Choice { get; } = new(0);

    public void Choose(int index) => Choice.OnNext(index);
}
```

The method gets the signal's value. To use a ReactiveUI command, write `"selectedIndexChanged": { "command": "Choose" }`. The control is then enabled only while the command can run.

## Which control

| The answer is | Use |
| --- | --- |
| On or off, at once | `Switch` |
| On or off, saved with the form | `CheckBox` |
| One of two to four | `SegmentedControl`, or `RadioButton`s |
| One of many | `ComboBox`, with [`itemList`](lists-and-data.md#a-drop-down-list) for your own items |
| A number | `NumberBox`, or `Slider` when the exact number does not matter |
| A date or a time | `DatePicker`, `TimePicker` |
| A colour | `ColorPicker` |
| Text | `TextField`; `"kind": "multiLine"` for more than one line. Enter then starts a new line, and Ctrl+Enter presses the form's default button |
| A keyboard shortcut | `ShortcutField` |

Hide a field that does not apply with `isVisible`, or group rarely used ones in an `Expander`. A short form is easier to finish.

The arrows of a `NumberBox` move by its `step`. A typed number is kept as it is typed, rounded to `decimals`, so a scale with a step of 5 still takes 93.

## Related pages

- [Messages and dialogs](messages-and-dialogs.md)
- [Lists, tables and trees](lists-and-data.md)
- [Layouts](layouts.md#bindings): every binding option.
