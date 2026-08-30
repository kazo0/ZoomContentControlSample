# ZoomContentControlSample — agent working notes

Sample app for exercising `ZoomContentControl` from the Uno Toolkit, consumed **from source** via
`ProjectReference` to `..\..\uno.toolkit.ui\src\Uno.Toolkit.UI\Uno.Toolkit.WinUI.csproj`.
That requires `src/crosstargeting_override.props` in the toolkit repo pinning `TargetFrameworkOverride`
to `desktop` (already in place, untracked there).

## Where things stand (2026-08-30)

- Toolkit branch **`fix/zoomcontentcontrol-centering`** (pushed, PR [unoplatform/uno.toolkit.ui#1628](https://github.com/unoplatform/uno.toolkit.ui/pull/1628)) fixes:
  - content jumping off-center when a slider/button/`FitToCanvas` zoom crosses the "content fits viewport" boundary (`K` sign was derived from the new zoom level against the old scroll value);
  - `AdditionalMargin` landing content off-center by 2×margin on axes where the padded content fits (`CalculateNewOffset` added the final offset after the `K` multiplication instead of removing it before);
  - unobserved exceptions from throwing `RenderedContentUpdated` handlers crashing the process (async-void containment);
  - plus a `Size.MultiplyBy(scaleX, scaleY)` Height/Width typo. Seven ZoomContentControl runtime tests green on the desktop head.
- Blog post publishing PR: [kazo0/kazo0.github.io#40](https://github.com/kazo0/kazo0.github.io/pull/40) (Toolkit Tuesdays — ZoomContentControl, dated 2026-08-25), media recorded from this app.
- This repo's working tree carries the (uncommitted) test hooks described below.

## Build & run (desktop)

```bash
cd ZoomContentControlSample
dotnet build -f net10.0-desktop -c Debug
./bin/Debug/net10.0-desktop/ZoomContentControlSample.exe
```

Stop the app before rebuilding — it locks its own bin. To attach the app to a specific DevServer:
build with `-p:UnoRemoteControlHost=localhost -p:UnoRemoteControlPort=<port>`.

## Scripted driving (no input injection needed)

The app has env-var test hooks (see `ZoomContentControlSample/ZccScript.cs`):

- `ZCC_SCRIPT` drives the **Image** tab's Zoomer, `ZCC_SCRIPT_XAML` the **XAML content** tab's.
- `ZCC_TAB=xaml` opens the XAML tab at startup.
- Script = `;`-separated ops: `wait:<ms>` | `zoom:+d` | `zoom:-d` | `zoom:=v` | `pan:dx,dy` | `fit` | `center` | `reset`.

Example (smooth zoom in, pan, zoom out, fit):

```bash
ZCC_SCRIPT="wait:6000;zoom:+0.03;wait:100;...;fit;wait:2000" ./ZoomContentControlSample.exe
```

## Agent environment constraints (this machine's agent shell)

The shell runs on a **non-interactive desktop**:

- `SendInput` / `mouse_event` / `SetCursorPos` / `CopyFromScreen` do **not** work.
- `PostMessage` mouse messages are ignored by Uno's Skia host (it uses pointer input).
- What **does** work: `PrintWindow(hwnd, hdc, 2)` for stills (`tools/shot.ps1`), and **ffmpeg gdigrab
  by window title** for stills and video (captures the client area, works while the window is occluded).

## Screen capture recipes

ffmpeg comes from `pip install --user imageio-ffmpeg`; binary at
`%APPDATA%\Python\Python312\site-packages\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v7.1.exe`.

```bash
# Video (~15 fps, blog-ready per kazo0.github.io conventions: H.264, yuv420p, faststart, no audio)
"$FF" -y -f gdigrab -framerate 15 -t 14 -i title=ZoomContentControlSample \
  -vf "crop=trunc(iw/2)*2:trunc(ih/2)*2" \
  -c:v libx264 -crf 23 -preset slow -pix_fmt yuv420p -movflags +faststart -an out.mp4

# Still frame (note: -frames:v must come AFTER -i)
"$FF" -y -f gdigrab -i title=ZoomContentControlSample -frames:v 1 shot.png
```

Recording flow: launch the app with a `ZCC_SCRIPT` (first op `wait:5000`–`wait:6000` for load),
poll until `(Get-Process ZoomContentControlSample).MainWindowHandle` is non-zero, wait ~2 s, then
start the gdigrab capture timed to cover the scripted sequence.

## Uno App MCP tools (preferred when starting a session HERE)

`.mcp.json` in this repo registers the `UnoApp` bridge + `UnoDocs`. Started from this workspace the
bridge resolves this repo's `global.json` (`Uno.Sdk 6.8.0-dev.19`) and launches an MCP-capable
DevServer host — unlike the toolkit repo, whose `Uno.Sdk 6.5.31` maps to host 6.5.153 (pre-MCP,
`/mcp` 404s; MCP needs 6.6+). Flow: `uno_health` → note the host port → build the app with
`-p:UnoRemoteControlPort=<port>` → run it → `uno_discover_tools` once the app connects.

## Toolkit runtime tests (for toolkit-side changes)

No `dotnet test`. Headless desktop run from the toolkit repo — the engine reads **env vars only**
(`--runtime-tests` alone just switches the page and idles at "Not initialized"):

```bash
cd ../../uno.toolkit.ui
dotnet build samples/Uno.Toolkit.Samples.Material/MaterialSampleApp.csproj -c Debug -f net10.0-desktop
cd samples/Uno.Toolkit.Samples.Material/bin/Debug/net10.0-desktop
UNO_RUNTIME_TESTS_RUN_TESTS='{"Filter":{"Value":"ZoomContentControl"}}' \
UNO_RUNTIME_TESTS_OUTPUT_PATH="<abs-path>/results.xml" \
./MaterialSampleApp.exe --runtime-tests
```
