# Messages and dialogs

Pick the quietest one that does the job. A dialog stops the person, so use it only when they must answer.

| You want to | Use |
| --- | --- |
| Say what is going on, all the time | A `StatusBar` |
| Say something that needs attention but can wait, with a button or two | An [`InfoBar`](#a-notice-in-the-window) |
| Say that something just worked | A [toast](#a-short-message) |
| Ask a question and wait for the answer | An [interaction](#ask-from-a-view-model) |
| Ask for a file or a folder | An interaction with [`files`](#files-and-the-clipboard) |
| Ask yes or no with no layout of your own | A [message box](#a-message-box) |

## A notice in the window

An `InfoBar` across the window is a flat band under the bars. Put the actions in its `children`.

```json
{
  "class": "Letters.Views.ChangedNotice",
  "viewModel": "Letters.ChangedModel",
  "root": { "type": "Column", "spacing": 0, "children": [
    { "type": "InfoBar", "kind": "warning", "message": "The file changed on disk.",
      "isVisible": { "bind": "HasChanged" }, "closed": "Ignore",
      "children": [
        { "type": "Button", "text": "Reload", "clicked": "Reload" },
        { "type": "Button", "text": "Ignore", "clicked": "Ignore" }
      ] }
  ] }
}
```

```csharp
using ReactiveUI.Primitives.Signals;

namespace Letters;

public sealed class ChangedModel
{
    public BehaviorSignal<bool> HasChanged { get; } = new(false);

    public void Reload() => HasChanged.OnNext(false);

    public void Ignore() => HasChanged.OnNext(false);
}
```

`kind` is `information`, `success`, `warning` or `error`. The close button hides the notice and signals `closed`. Tab reaches it, and Space, Enter or Escape closes it. Set `"isClosable": false` when the person has to deal with it.

Screen readers speak a notice when it appears.

## A short message

A toast shows for as long as it takes to read, then goes away by itself.

```csharp
window.Host.ShowToast("Saved", InfoKind.Success);
```

Never put anything in a toast that a person must not miss.

## Ask from a view model

A view model should not know about windows. It asks through an interaction, and the view answers.

This uses ReactiveUI's `Interaction<TInput, TOutput>`. Any member with a `RegisterHandler` of the same shape works too.

```csharp
using ReactiveUI;

namespace Letters;

public sealed record DeleteQuestion(string Name);

public sealed class LetterModel
{
    public Interaction<DeleteQuestion, bool> ConfirmDelete { get; } = new();

    public Interaction<RenameRequest, string?> AskName { get; } = new();

    public async Task DeleteAsync()
    {
        if (await ConfirmDelete.Handle(new("Draft")))
        {
            // Delete the letter.
        }
    }
}
```

The layout says which view answers each one:

```json
{
  "class": "Letters.Views.LetterView",
  "viewModel": "Letters.LetterModel",
  "root": { "type": "Column" },
  "interactions": [
    { "bind": "ConfirmDelete", "view": "Letters.Views.DeleteView" },
    { "bind": "AskName", "viewModel": "Letters.RenameModel" }
  ]
}
```

The view is a layout whose view model is the question. A button with a `dialogAction` closes it:

```json
{
  "class": "Letters.Views.DeleteView",
  "viewModel": "Letters.DeleteQuestion",
  "root": { "type": "Dialog", "title": "Delete this letter?", "children": [
    { "type": "Label", "text": { "bind": "Name" } },
    { "type": "Row", "children": [
      { "type": "Spacer" },
      { "type": "Button", "text": "Delete", "dialogAction": "accept" },
      { "type": "Button", "text": "Keep it", "dialogAction": "cancel", "isDefault": true }
    ] }
  ] }
}
```

A dialog is never taller than its window. When there is too little room, the parts with a `grow`, such as a list, a tab view or a `ScrollView`, give theirs up and scroll, and the buttons stay in view. So put a long form in a `ScrollView` with `"grow": 1`, above the buttons. The form is then shown whole when it fits, and scrolls when it does not.

Name buttons after what they do. "Delete" and "Keep it" are easier to choose between than "Yes" and "No".

### Get a value back

When the person types or picks something, use `viewModel` instead of `view`. The build makes a new one from the question, shows its view, and answers with its `Result`.

```csharp
using ReactiveUI.Primitives.Signals;

namespace Letters;

public sealed record RenameRequest(string Name);

public sealed class RenameModel(RenameRequest request)
{
    public BehaviorSignal<string> Name { get; } = new(request.Name);

    public string Result => Name.Value;
}
```

```json
{
  "class": "Letters.Views.RenameView",
  "viewModel": "Letters.RenameModel",
  "root": { "type": "Dialog", "title": "Rename", "children": [
    { "type": "TextField", "accessibleName": "Name", "text": { "bind": "Name", "mode": "twoWay" } },
    { "type": "Row", "children": [
      { "type": "Spacer" },
      { "type": "Button", "text": "Rename", "dialogAction": "accept", "isDefault": true },
      { "type": "Button", "text": "Cancel", "dialogAction": "cancel" }
    ] }
  ] }
}
```

A cancelled dialog answers with the output's default, so give it an output that can be `null`, such as `string?`.

To check an answer before the dialog closes, bind `dialogResult` to an `IObservable<bool>` instead of using `dialogAction`. Send `true` when the answer is good.

## Files and the clipboard

An interaction can also open the system's file chooser or use the clipboard, with no view:

```json
{
  "class": "Letters.Views.FilesView",
  "viewModel": "Letters.FilesModel",
  "root": { "type": "Column" },
  "interactions": [
    { "bind": "PickLetters", "files": { "title": "Open letters", "multiple": true,
      "filters": [ { "name": "Letters", "patterns": [ "*.letter" ] } ] } },
    { "bind": "PickTarget", "files": { "title": "Save as", "save": true } },
    { "bind": "CopyText", "clipboard": "copy" }
  ]
}
```

```csharp
using ReactiveUI;

namespace Letters;

public sealed class FilesModel
{
    public Interaction<string, string[]> PickLetters { get; } = new();

    public Interaction<string, string?> PickTarget { get; } = new();

    public Interaction<string, bool> CopyText { get; } = new();
}
```

[Interactions](layouts.md#interactions) lists every option.

## A message box

`MessageDialogs` asks without a layout, such as before the first window has a view:

```csharp
var request = new MessageRequest("Quit", "Two letters are not saved.", MessageKind.Question, MessageButtons.YesNoCancel);
using var asked = MessageDialogs.Show(window, request).SubscribeSafe(answer => Quit(answer), onError);
```

## Related pages

- [Menus, tool bars and modes](menus-and-tool-bars.md)
- [Forms](forms.md)
- [Accessibility](accessibility.md)
