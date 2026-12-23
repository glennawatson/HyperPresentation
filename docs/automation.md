# Test an app by driving it

`HyperPresentation.Automation` runs your controls in a window that shows on no screen, and lets a test use them as a person would. The test finds a control by what a person sees, waits until it can be used, then clicks, types and reads. The same test can also [drive a real window on the desktop](#drive-a-real-window).

A window with no display needs no driver and no second process, so the same test runs on Linux, Windows and macOS and in CI. It works with any test framework. The examples here use TUnit.

## A first test

Add the `HyperPresentation.Automation` package to the test project. Then open a page over the controls and use them.

```csharp
using HyperPresentation.Automation;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

public sealed class SignInTests
{
    [Test]
    public async Task SignIn_WithAName_ShowsAGreeting(CancellationToken cancellationToken)
    {
        await using var page = await UiPage.LaunchAsync(BuildSignIn, cancellationToken);

        await page.GetByLabel("Name").FillAsync("Ada", cancellationToken);
        await page.GetByRole(AccessibleRole.Button, "Sign in").ClickAsync(cancellationToken);

        await page.GetByText("Welcome, Ada").WaitForCountAsync(1, cancellationToken);
    }

    private static IElement BuildSignIn()
    {
        var greeting = new Label();
        var name = new TextField();
        var signIn = new Button { Text = "Sign in" };
        _ = signIn.Clicked.SubscribeSafe(_ => greeting.Text = $"Welcome, {name.Text}");

        // The label before a field names it.
        var root = new Column();
        root.Add(new Label { Text = "Name" });
        root.Add(name);
        root.Add(signIn);
        root.Add(greeting);
        return root;
    }
}
```

`LaunchAsync` starts a thread for the window and builds the controls on it. The method you pass can return a generated view, a control you built in code, or anything else that is an `IElement`. Disposing the page closes the window and ends the thread.

## Find a control

A locator says how to find a control. It finds nothing when you make it. Each step looks again, so a locator made before a control exists still works once the control is there.

| To find | Write |
| --- | --- |
| A control of one kind | `page.GetByRole(AccessibleRole.Button)` |
| A control of one kind with a name | `page.GetByRole(AccessibleRole.Button, "Save")` |
| Anything that shows some words | `page.GetByText("Welcome")` |
| The field a label names | `page.GetByLabel("Name")` |
| The control with a `Name` you gave it | `page.GetById("save")` |

Words match any part of the name and ignore capitals. Pass `true` as the last argument to match the whole name in the same capitals. `GetById` always matches the whole identifier.

These are the names a screen reader speaks, so a test that finds its controls this way also checks that the app is [accessible](accessibility.md).

A step needs its locator to match one control. When it matches more, the step fails at once and lists what it found. Narrow the locator, or choose one match:

```csharp
var rows = page.GetById("songs").GetByRole(AccessibleRole.ListItem);

await rows.First.ClickAsync(cancellationToken);
await rows.Nth(2).ClickAsync(cancellationToken);
await rows.Last.ClickAsync(cancellationToken);
```

A locator made from another locator looks only inside what the first one matches.

## Act on a control

Every step waits until the control is ready, acts, then waits until the window has come to rest. So the next line of the test sees the result.

| Step | What it does |
| --- | --- |
| `ClickAsync` | Moves the pointer to the middle of the control, presses and releases. Takes a button and held keys. |
| `HoverAsync` | Moves the pointer to the middle of the control. |
| `ScrollAsync` | Turns the wheel over the control. |
| `FocusAsync` | Gives the control the keyboard. |
| `PressAsync` | Gives the control the keyboard, then presses a key. |
| `TypeAsync` | Gives the control the keyboard, then types after what is there. |
| `DoubleClickAsync` | Clicks twice with no pause between. `ClickAsync` also takes a `UiClicks` with any count. |
| `FillAsync` | Replaces all the text of anything that takes text: a text field, a number box or an editor the app draws itself. |
| `CheckAsync`, `UncheckAsync`, `SetCheckedAsync` | Clicks a check box, switch or radio button unless its mark is already as asked. |
| `SelectAsync` | Chooses an item of a drop-down list by its words: opens the list, turns the wheel until the item shows, and clicks it. |
| `SetValueAsync` | Sets the number of a slider, number box or other range. |

Before a pointer step acts, the page checks that:

1. The locator matches one control.
2. The control is enabled.
3. The control has a size.
4. The control has stopped moving, when something is animating.
5. The middle of the control is inside the window. The page scrolls it into view first.
6. Nothing else would take the pointer there, such as a dialog, a menu or another control on top.

A check that fails is tried again after the next frame, until the time allowed runs out. No test needs a sleep.

The page can also act with no locator, on whatever has the keyboard or wherever the pointer is: `page.PressAsync`, `page.TypeAsync`, `page.MovePointerAsync`, `page.PointerDownAsync` and `page.PointerUpAsync`. Use the pointer steps to drag.

## Read and wait

```csharp
var save = page.GetById("save");

var count = await page.GetByRole(AccessibleRole.ListItem).CountAsync(cancellationToken);
var words = await page.GetByLabel("Name").TextAsync(cancellationToken);
var node = await save.NodeAsync(cancellationToken);

await save.WaitForStatesAsync(AccessibleStates.Enabled, cancellationToken);
await page.GetById("status").WaitForTextAsync("Saved", cancellationToken);
await page.GetByRole(AccessibleRole.Dialog).WaitForGoneAsync(cancellationToken);
await page.GetByRole(AccessibleRole.ListItem).WaitForCountAsync(3, cancellationToken);
await save.WaitForAsync(static found => found.Bounds.Width > 100, "be wider than 100", cancellationToken);
```

`TextAsync` gives the text of a field, else the value of a control such as a slider, else its name. `NodeAsync` gives everything a screen reader is told about the control. `CountAsync` and `AllAsync` answer at once with what is there. The other reads wait for one match.

## When a step fails

A step that runs out of time throws a `TimeoutException` that says what it was waiting to do and what stopped it:

```text
Timed out after 5000 ms waiting to click Button "Delete": it is disabled.
```

The reasons are "nothing matches", "it is disabled", "it has no size", "it is moving", "it is scrolling into view", "it is outside the window", "… is in the way", "a dialog, popup or menu is open over it" and "a drop-down list is open over the window".

When the window itself is not at rest, the message ends with what it is waiting for: "work posted to the window's thread is waiting", "the controls are waiting to be laid out" or "the system has not drawn the frame the window asked for". `UiPage.Unrest` gives the same words.

`DescribeAsync` writes the whole window as an outline, which shows what a locator can find:

```text
- Application "Automation"
  - Window "Automation"
    - Panel
      - Label "Name"
      - Edit "Name": "Ada"
      - Button "Sign in" [focused]
```

`ScreenshotAsync` copies the last frame. Save it as a PNG with `ClipboardPictures.ToPng`:

```csharp
var picture = await page.ScreenshotAsync(cancellationToken);
await File.WriteAllBytesAsync("failure.png", ClipboardPictures.ToPng(picture, cancellationToken), cancellationToken);
```

## Time allowed

A step has five seconds unless you say otherwise. Set the time for a page in its options, or for one locator:

```csharp
await using var slow = await UiPage.LaunchAsync(
    static () => new Column(),
    new UiPageOptions { Timeout = TimeSpan.FromSeconds(30), Width = 1280, Height = 720 },
    cancellationToken);

await slow.GetById("report").WithTimeout(TimeSpan.FromMinutes(2)).ClickAsync(cancellationToken);
```

`UiPageOptions` also sets the size of the window, its scale, and the theme, contrast and motion settings the controls see.

## Reach the app itself

The controls live on the page's thread. Use `InvokeAsync` to read or change them from a test, and `ResizeAsync` to change the size of the window.

```csharp
await page.InvokeAsync(static ui => ui.Host.CloseAllPopups(), cancellationToken);
var title = await page.InvokeAsync(static ui => ui.Title, cancellationToken);
await page.ResizeAsync(400, 300, cancellationToken);
```

To attach the controls yourself, for example with `UiWindow.Show` for a view and its view model, give `LaunchAsync` a method that takes the window and returns the `UiWindow` attached to it.

## Drive a real window

`LaunchOnDesktopAsync` runs the same steps on a real window, drawn by the real backend and shown by the desktop. Give it the method your app opens its window with: the `PlatformHost.OpenWindow` of the platform project your test references.

```csharp
await using var desktop = await UiPage.LaunchOnDesktopAsync(
    static () => PlatformHost.OpenWindow("org.example.Mail", RenderBackendPreference.Cpu, NullLogger.Instance),
    static () => new Column(),
    new UiPageOptions(),
    cancellationToken);

await desktop.GetByRole(AccessibleRole.Button, "Send").ClickAsync(cancellationToken);
```

The page puts a `DrivenWindow` in front of the real window and attaches the controls to that. A `DrivenWindow` passes everything on and adds the keys, text and pointer the page sends. So:

- The page does not move the system's pointer or need the window to be in front. Other work on the desktop goes on.
- What a person does to the window still arrives. Keep hands off while a test runs.
- A window the desktop draws no frames for, such as a minimised one, never comes to rest, so its steps time out. The same goes for a session with no desktop, such as Windows over SSH.
- `NodeAsync` gives a control's place on the screen, as a screen reader is told it. The page takes the window's own place off before it points, so a window anywhere on the screen is clicked in the right spot.
- `ScreenshotAsync` needs a window drawn on the CPU. Open it with `RenderBackendPreference.Cpu`, as above.
- `ResizeAsync` asks the desktop for the size. The desktop may give another.
- The size, scale and platform settings in `UiPageOptions` are for the window with no display. A real window takes its size from `UiPageOptions.Window`.

On macOS a window belongs to the first thread of the process. There, call `DriveOnThisThread` from `Main`. It opens and pumps the window on the calling thread and runs your steps on another:

```csharp
await UiPage.DriveOnThisThread(
    static () => PlatformHost.OpenWindow("org.example.Mail", RenderBackendPreference.Cpu, NullLogger.Instance),
    static window => UiWindow.Attach(window, new Column(), new UiWindowOptions("Mail", 800, 600)),
    new UiPageOptions(),
    static async (mail, stop) => await mail.GetByRole(AccessibleRole.Button, "Send").ClickAsync(stop),
    cancellationToken);
```

## Drive the whole app

The app class the build writes from [`app.ui.json`](app-description.md) has an `Open` method that takes a window. Give it the page's window, and the test runs the whole app: its main layout, its theme and its own start-up code.

```csharp
var app = new MailApp();
await using var whole = await UiPage.LaunchAsync(window => app.Open(window.ToAccessibleWindow()), new UiPageOptions(), cancellationToken);

await whole.GetByRole(AccessibleRole.Button, "Send").ClickAsync(cancellationToken);
```

Use `LaunchOnDesktopAsync` with the same method to run the whole app in a real window.

## Controls that come and go

Controls can be added and removed while the app runs, with `Add` on a panel and `Panels.Remove`. A locator looks again on every step, so it finds a control added after the locator was made, and `WaitForGoneAsync` ends when a control is removed.

```csharp
await page.GetByRole(AccessibleRole.Button, "Add row").ClickAsync(cancellationToken);
await page.GetByText("Row 4").WaitForCountAsync(1, cancellationToken);
await page.GetByRole(AccessibleRole.Button, "Remove row").ClickAsync(cancellationToken);
await page.GetByText("Row 4").WaitForGoneAsync(cancellationToken);
```

## What it does not do

- It does not drive an app in another process. The test opens the window itself, in the test's process. Tools built on AT-SPI or UI Automation can find the controls of a separate running app by the same roles, names and identifiers.