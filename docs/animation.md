# Animation

A storyboard moves numbers on elements over time: it can fade a notice in, slide a panel, or fill a meter. Write one in a layout or in C#.

Motion distracts many people, so use it only to show where something came from or went. Keep it short.

## Motion is off until you turn it on

`UiWindowOptions.ReduceMotion` is `true` unless you set it. While it is on, a storyboard goes straight to its end and still signals `Finished`, so your app works the same with no motion. Set it from the person's own choice, such as a setting in your app or the system's reduced motion preference. See [app lifecycle](app-lifecycle.md#the-window-and-the-system).

## Write a storyboard in a layout

Put `storyboards` after `root`, because the tracks name elements in it.

```json
{
  "class": "MyApp.Views.NoticeView",
  "viewModel": "MyApp.ViewModels.NoticeViewModel",
  "root": { "type": "Column", "children": [
    { "type": "InfoBar", "name": "saved", "title": "Saved" }
  ] },
  "storyboards": {
    "reveal": {
      "tracks": [
        { "element": "saved", "property": "opacity", "from": 0, "to": 1 },
        { "element": "saved", "property": "offsetY", "from": -12, "to": 0 }
      ],
      "startsWhen": { "bind": "WasSaved" }
    }
  }
}
```

The view has a property for each storyboard, so code can run it too: `view.Reveal.Start()`.

| Storyboard member | Meaning |
| --- | --- |
| `tracks` | What moves. All tracks run together. Required. |
| `repeats` | How many times it runs. 1 if left out; 0 runs until it is stopped. |
| `autoReverse` | Whether each run goes back to its start, taking as long again. |
| `startsShown` | Whether it starts when the layout is first in a window. |
| `startsWhen` | A `bool` on the view model. The storyboard starts each time it becomes `true`. One with 0 repeats stops when it becomes `false`. |

| Track member | Meaning |
| --- | --- |
| `element` | The element's `name`. Required. |
| `property` | What moves. Required. See [what can move](#what-can-move). |
| `to` | The last value. Required. |
| `from` | The first value. Left out, the track starts from the value the element has. |
| `duration` | The time it takes, in milliseconds. 150 if left out. |
| `delay` | How long it waits at its first value, in milliseconds. |
| `easing` | `out` (the default) slows to a stop, `in` speeds up, `inOut` does both, `linear` keeps one speed. |

## Write a storyboard in C#

```csharp
var reveal = new Storyboard(
    new AnimationTrack(saved, AnimatedProperties.Opacity, 1) { From = 0 },
    new AnimationTrack(saved, AnimatedProperties.OffsetY, 0) { From = -12, Easing = Easing.Out });

reveal.Finished.Subscribe(_ => viewModel.Shown());
reveal.Start();
```

Dispose a storyboard you make yourself. The ones in a layout are disposed with its top element.

## What can move

| Property | What it does | What else moves |
| --- | --- | --- |
| `opacity` | Fades the element and everything in it, from 0 to 1. | Nothing |
| `offsetX`, `offsetY` | Shifts the element and where it can be pressed, in pixels. | Nothing |
| `width`, `height`, `grow` | Changes the room the element takes. | What is around it |

A track can also move any settable number an element has, such as a meter's `value`. In C#, describe the property with the methods that read and write it. This uses no reflection, so it works in a trimmed app.

```csharp
var level = new AnimatedProperty(
    "Value",
    static element => ((Meter)element).Value,
    static (element, value) => ((Meter)element).Value = value);
```

An element with an opacity of 0 keeps its room and can still be used. Set `isVisible` to `false` to hide one nobody should use.

## What to expect

- Start, stop and read a storyboard on the window's thread.
- `Start` runs it from the beginning, even when it is already running. `Stop` leaves each property at the value it has reached and does not signal `Finished`.
- A storyboard started before its elements are in a window waits until they are.
- When two running storyboards move the same property, the one started last wins.
- A storyboard ends, with no signal, when the element of its first track leaves the window.
- The window draws frames only while something moves.
