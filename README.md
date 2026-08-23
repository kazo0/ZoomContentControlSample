# ZoomContentControlSample

A runnable Uno Platform sample for the
[Toolkit Tuesdays: ZoomContentControl](https://kazo0.dev/toolkit-tuesday/2026/08/22/toolkit-tuesday-zoomcontentcontrol.html)
post on [kazo0.dev](https://kazo0.dev).

Scaffolded with:

```bash
dotnet new unoapp -preset blank -toolkit -o ZoomContentControlSample -n ZoomContentControlSample
```

The `-toolkit` flag is what wires up Uno Toolkit: it adds `Toolkit` to `<UnoFeatures>` in the
csproj, merges `<ToolkitResources />` into `App.xaml`, and puts the
`xmlns:utu="using:Uno.Toolkit.UI"` namespace on `MainPage.xaml`. Nothing else was needed to start
using `ZoomContentControl`.

## Running it

```bash
dotnet run --project ZoomContentControlSample/ZoomContentControlSample.csproj -f net10.0-desktop
```

Other heads: `net10.0-android`, `net10.0-ios`, `net10.0-browserwasm`.

## What's in here

| File | Purpose |
| --- | --- |
| `MainPage.xaml` | A two-tab `Pivot` that hosts the demos. |
| `ImageZoomView.xaml` | Demo 1 — a big bitmap you can zoom and pan. |
| `XamlContentZoomView.xaml` | Demo 2 — an ordinary XAML tree in the same control. |
| `ClampHost.cs` | A 20-line panel that stops `ZoomContentControl` from inflating its parent. |
| `Assets/profile.png` | The 2048 x 1817 image used by demo 1. |

Both demos put a settings panel next to the control so every property in the post is something you
can flip while the app is running, rather than something you have to take my word for.

## Interacting with it

These come for free, no code:

- **Ctrl + Mouse Wheel** zooms in and out, centered on the cursor
- **Mouse Wheel** scrolls vertically, **Shift + Mouse Wheel** scrolls horizontally
- **Middle-click + drag** pans

There's no built-in pinch or double-tap gesture, which is exactly why both demos drive `ZoomLevel`
from buttons and a slider too.

## Demo 1 — an image

The whole thing is this:

```xml
<utu:ZoomContentControl x:Name="Zoomer"
                        MinZoomLevel="0.05"
                        MaxZoomLevel="8"
                        AutoFitToCanvas="True"
                        AutoCenterContent="True">
    <Image Source="ms-appx:///Assets/profile.png"
           Stretch="None" />
</utu:ZoomContentControl>
```

Two things are load-bearing:

- **`Stretch="None"`** on the `Image`. The control measures its content to work out `ContentSize`,
  and a stretching `Image` will happily size itself to the viewport — at which point it's already
  "fit" and there is nothing left to zoom into. `Stretch="None"` makes the `Image` report its
  natural 2048 x 1817, and now zooming means something.
- **`AutoFitToCanvas="True"`** so the image opens fully visible instead of cropped to its
  top-left corner at 100%. It re-fits whenever the content or the viewport resizes, so it survives
  a window resize too.

The side panel wires the rest up:

- A `Slider` two-way bound to `ZoomLevel` — that's the entire "bindable zoom" story, no converters
  and no code-behind.
- `-` / `+` buttons that nudge `ZoomLevel` by `0.2`. The control clamps to
  `MinZoomLevel`/`MaxZoomLevel` on its own; the buttons check anyway so the intent is readable.
- **Fit to canvas** (`FitToCanvas()`), **Center content** (`CenterContent()`), and
  **Reset viewport** (`ResetViewport()`, which is `ResetZoom()` + `CenterContent()`).
- Toggles for `IsZoomAllowed`, `IsPanAllowed`, `AutoFitToCanvas`, `AutoCenterContent`, and
  `AllowFreePanning`. Turning off `AllowFreePanning` is the clearest one to feel: the content stops
  being draggable past the viewport edges.
- Sliders for `ScaleWheelRatio` (default `0.0006`) and `PanWheelRatio` (default `0.25`). Drag the
  first one up if wheel zooming feels sluggish on your machine.

The `%` readout comes from the `ZoomLevelChanged` event rather than a binding, because
`ZoomLevelChangedEventArgs` hands you `OldZoomLevel`, `NewZoomLevel`, and `FromMouseWheelPanning`,
and that's more interesting than a `StringFormat` would have been.

## Demo 2 — ordinary XAML content

Same control, no bitmap anywhere. The content is a fixed 900 x 560 `Grid` holding `Border`s,
`Rectangle`s, `Ellipse`s, `TextBlock`s — and, deliberately, a `Button`, a `TextBox`, and a
`CheckBox`.

Two things this demo is here to prove:

1. **Zoomed content stays live.** Zoom to 400% and click the button; the counter still goes up, the
   `TextBox` still takes focus and types. The control scales and translates its content with a
   `ScaleTransform` and a `TranslateTransform`, so hit testing scales right along with it. It isn't
   a snapshot.
2. **Vector content stays crisp.** There's a 6pt `TextBlock` in the right-hand node that's
   unreadable at 100% and perfectly legible at 400%, which is the difference between zooming XAML
   and zooming a bitmap.

`AutoFitToCanvas` is deliberately left off here so the diagram opens at 100% and you have to pan
around it — the opposite default from demo 1, so you can feel both.

`AdditionalMargin="48"` adds unscaled breathing room around the content, so you can drag slightly
past the edges instead of jamming the diagram against the viewport border. It also gets subtracted
from the viewport inside `FitToCanvas()`, so "fit" leaves that margin visible.

### `ElementOnFocus`

The `ComboBox` in the panel sets `ElementOnFocus` to one of the three nodes:

```csharp
Zoomer.ElementOnFocus = FocusSelector.SelectedIndex switch
{
    1 => ShellNode,
    2 => CounterNode,
    3 => ShapesNode,
    _ => null,
};
```

Setting the property calls `SetLocalFocus(...)` for you (and `ClearLocalFocus()` when it's null),
which re-points the control's `ContentSize` at that one element and then fits and centers around
it. Picking "Live controls" zooms straight to that node; picking "(whole diagram)" backs out to the
full tree.

Two constraints worth knowing, both straight out of `SetLocalFocus`: the target has to be a
**loaded descendant of the content** with a non-zero size, and if it isn't, the call is quietly
ignored (or clears the focus). So this is a runtime API, not something to set before the tree is up.

## API notes

Verified against `Uno.Toolkit.WinUI` 9.2.0-dev.18, since the reference docs and the shipped control
have drifted apart in a couple of places:

- The fit-to-viewport property is **`AutoFitToCanvas`**, not `AutoFit`.
- There is **no** `ZoomTo(float)` or `ZoomToRect(Rect)`. Older how-to snippets mention them; they
  aren't on the control. Set the `ZoomLevel` property directly, or call `FitToCanvas()`.
- The methods that do exist: `CenterContent()`, `FitToCanvas()`, `ResetViewport()`, `ResetZoom()`,
  `ResetScroll()`, `SetLocalFocus(FrameworkElement?)`, `ClearLocalFocus()`,
  `UpdateLocalFocusOffset()`.
- The events: `ZoomLevelChanged`, `RenderedContentUpdated`, `IsActiveChanged`, `ContentSizeChanged`,
  `ViewportSizeChanged`.

## One gotcha in the sample itself

`MainPage.xaml` uses a plain `<Pivot>` with no `SelectedIndex`. Setting `SelectedIndex` in XAML
throws a `NullReferenceException` in `Pivot.SynchronizeSelectedItem()` on Uno, because the
generated code assigns it before the `PivotItem`s are added. Set it in code-behind after
`InitializeComponent()` if you need a non-zero starting tab. Nothing to do with
`ZoomContentControl` — just a landmine I stepped on building this.
