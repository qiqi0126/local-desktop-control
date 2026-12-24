---
name: local-desktop-control
description: Directly control the user's real Windows desktop (not a virtual desktop or cloud PC) — screenshots, window management, precise mouse and keyboard input, UI Automation control tree, OCR text localization, clipboard, app launching and batch execution. Use when the user asks to view or operate the local screen, click UI, type text, open apps, or complete cross-app desktop tasks.
metadata:
  display_name: 本地桌面直控
  display_description: Directly control this Windows PC's real desktop — screenshot observation, mouse/keyboard input, precise window and UI automation, OCR localization, clipboard and app launching, with batch execution and foreground guards. No virtual PC or cloud PC required.
---

# Local Desktop Control (dc engine)

> This file is the complete English translation of the runtime skill `skills/local-desktop-control/SKILL.md` (which remains Chinese because it is optimized for the primary Doubao agent). Both files must be kept in sync.

This skill bundles a local desktop control engine that **runs on the real interactive desktop of the user's current Windows PC** (not a virtual desktop, not a cloud PC). It is invoked through `scripts/dc.ps1`: on first run it compiles `scripts/DesktopControl.cs` into a cached executable, and reuses that cache afterwards.

- Every command outputs **one line of UTF-8 JSON**: success `{"ok":true,...}`, failure `{"ok":false,"error":"...","code":"..."}`; exit code 0 / 1.
- Requirements: Windows 10/11 + Windows PowerShell 5.1 + .NET Framework 4.x (all in-box). OCR uses the built-in Windows OCR engine (Chinese `zh-Hans-CN`).

## Invocation

The bundled scripts live in `scripts/dc.ps1` **next to this SKILL.md**. Let `<SKILL_DIR>` be the skill directory and run in PowerShell:

```powershell
$dc = "<SKILL_DIR>\scripts\dc.ps1"
powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $dc <command> [options...]
```

You can also call `& $dc <command> [options...]` directly (works in both PowerShell 7 and Windows PowerShell).

> If `<SKILL_DIR>\scripts\dc.ps1` does not exist, the plugin files were not synced completely: tell the user and ask them to re-enable or update “本地桌面直控” in the plugin management page. Do not fabricate scripts.

- **Option syntax**: `--name value` or `--name=value`; boolean flags are written as `--flag`.
- **Quotes and special characters**: passing `<command>` through `powershell.exe -File` strips embedded double quotes. When text contains quotes, newlines or complex punctuation, **write it to a UTF-8 file and use `--text-file <file>`**; always use `--file <JSON file>` for `batch`.
- **Batch**: write consecutive steps into a JSON array file and run `batch --file <path>` once (runs sequentially in one process, avoids repeated startup cost and is less likely to be interrupted by user activity):

```json
[
  ["window", "activate", "--title", "Notepad"],
  ["key", "type", "--text", "Hello", "--fg-title", "Notepad"],
  ["screenshot", "--out", "C:\\temp\\after.png"]
]
```

File encoding must be UTF-8. Any failing step stops the batch and returns `failed_index`; add `--continue-on-error` to keep executing remaining steps.

## Mandatory Operating Rules

1. **Observe first, act second, verify third**:
   - Start with `info` to read screen/cursor/foreground window; then `screenshot` to see the picture (open the returned image path with the Read tool); use `ocr` for precise text localization and `uia tree` for controls.
   - After every click/input/window action, verify the result with a fresh `screenshot`, `uia tree`, `uia text` or `pixel`; if nothing changed, re-observe — **never click blindly again**.
2. **The user may be using this computer at the same time.** Before coordinate clicks and keyboard input, the target window must be in the foreground:
   - Call `window activate --title "<title substring>"` (or `--hwnd` / `--process`) first; on failure it returns `code=ACTIVATE_FAILED` — **stop input** and re-observe.
   - Every `mouse` / `key` command accepts `--fg-title "<title substring>"`, `--fg-hwnd <handle>` or `--fg-process <process name>` to verify the foreground window right before acting; a mismatch immediately returns `FOREGROUND_MISMATCH`. **Recommended: keep `window activate` and the following input steps in the same batch, and add `--fg-title` to every input command**.
   - Prefer `uia click` (triggers controls through UI Automation patterns such as Invoke/Toggle, independent of coordinates and foreground); use screenshot-coordinate clicks only when no usable control exists.
3. **Text input**:
   - Always type text (especially Chinese) with `key type --text "..."` or `--text-file <file>` (Unicode injection that bypasses Chinese IMEs). **Never type text letter-by-letter with `key press`** — with a Chinese IME active, letter keys are intercepted by the IME.
   - Clear an input and refill: focus first, `key press ctrl+a`, then `key type ...`. If `ctrl+a` has no effect in that control (some Win32/WinForms controls ignore Ctrl+A after Unicode text injection — verified), use the fallback: `key press ctrl+home` → `key press ctrl+shift+end` → `key type ...`.
   - For long text (>500 chars) or heavy punctuation: use `key type --method paste --text-file <file>`, or `clipboard set --text-file <file>` followed by `key press ctrl+v`.
   - If an input supports ValuePattern, prefer `uia set` (check the element info from `uia tree` for a `Value` pattern).
4. **Coordinates and screenshot mapping**:
   - All coordinates are **physical-pixel screen coordinates** (negative allowed on multi-monitor setups; trust `info.virtual_screen`); out-of-bounds returns `OUT_OF_SCREEN`.
   - `screenshot` returns `region=[x,y,w,h]` and `scale`. **When unscaled (scale=1), screen coordinates = region top-left + image coordinates.** If `--scale` or `--max-width` was used: `screen_x = region.x + image_x / scale`, `screen_y = region.y + image_y / scale`.
   - `screenshot --window` uses `PrintWindow` to capture the window itself (even when covered), `captured_by=printwindow`, with `region` equal to the window rectangle; on failure it falls back to a screen capture (`captured_by=screen`).
5. **OCR**:
   - First take an unscaled `screenshot` (scale=1), then run `ocr --image <original path>`; for small UI fonts use `--upscale 2` (coordinates are automatically mapped back to the original image).
   - Each line has `text` (may contain spaces), `compact` (concatenated without spaces), `x,y,width,height,cx,cy` and `words[]` (each word also has `cx,cy`). Click using the target word/line `cx,cy`.
   - Region-only OCR: `--region x,y,w,h` uses **original-image pixel coordinates**; returned coordinates are automatically offset back to the original image.
6. **Do not destroy user data**:
   - Do not close or rewrite the user's unsaved documents/chat windows unless the task explicitly requires it; do not clear the clipboard or change system settings.
   - Use `window close` only for windows the task requires closing, or when no unsaved changes exist.
   - If `info.elevated=false`, input into “Run as administrator” windows is rejected by Windows UIPI; this is not an engine failure — tell the user to run Doubao or the target app as administrator.

## Command Reference

### Observation

| Command | Description |
| --- | --- |
| `info` (alias `screen`) | Returns `virtual_screen`, `monitors[]` (bounds / working_area / dpi / scale), `cursor`, `foreground` window, `elevated`, `desktop_input_accessible`. |
| `screenshot [options]` | Capture and save PNG/JPG. Returns `path,image_width,image_height,region,scale,captured_by,cursor`. Options: `--out <path>` (default `%TEMP%\DoubaoDesktopControl\shots\shot-<time>.png`), `--window <hwnd or title substring>`, `--monitor <index>` (`all` or `-1` for all monitors), `--region x,y,w,h`, `--scale <0.05~4>`, `--max-width <px>`, `--format png|jpg`, `--quality 10~100`. |
| `pixel --x X --y Y` | Read the color of one screen pixel; returns `color` (`#RRGGBB`) and `rgb`. |
| `windows [--filter <text>] [--process <name>] [--all] [--limit N]` | List top-level windows in z-order with `hwnd,title,class,process,pid,rect,center,minimized,maximized,active,visible`. By default only visible normal windows; `--all` includes hidden/tool windows. |
| `uia tree [options]` | Dump the UI Automation control tree. Returns `root, count, truncated, elements[]`; each element has `i, depth, role, name, aid (automation-id), cls, rect, center, enabled, focused, patterns[], value?, toggle?, expand?`. |
| `uia text [scope options]` | Read window text (prefers a Document with TextPattern, then focused element ValuePattern). Returns `text, length, truncated, via`. |
| `ocr [options]` | OCR text localization. `--image <image>` (omitted = capture the full screen now), `--region x,y,w,h`, `--upscale 1~3`. Returns `lines[]` (with `text,compact,x,y,width,height,cx,cy,words[]`) and `text`. |

UIA scope/filter options (shared by `uia tree/click/set/focus/text`): `--hwnd <handle>`, `--title <title substring>`, `--process <name>` (defaults to the current foreground window when none given; `--desktop` means the desktop root); `--max-depth <default 10>`, `--max-elements <default 300>`, `--interactive-only` (interactive controls only), `--include-offscreen`, `--filter <text>` (substring over name/aid/class/value/role).

Element selectors (shared by `uia click/set/focus`): `--index <i from tree>`, or `--name <name substring>` (add `--exact` for exact match) / `--automation-id <value>` / `--role <role>` / `--class <class>`, together with `--nth <0-based index>`. **When multiple elements match and `--nth` is absent, the tool never guesses** — it returns `AMBIGUOUS_ELEMENT` with `candidates[]`; narrow the selector or pass `--nth`. When using `--index`, pass exactly the same scope/filter options as the earlier `uia tree` call.

### Window operations

`window <subcommand> [--hwnd N | --title <substring> | --process <name>]`

- `activate` (alias `focus`): restore if minimized and bring to foreground; failure returns `ACTIVATE_FAILED` with the current foreground info.
- `minimize` / `maximize` / `restore` / `close` (posts WM_CLOSE).
- `move` (aliases `resize`/`set`): `--x --y --width --height` (omitted fields keep current values; width/height must be ≥ 50).
- `state`: return one window's information. `window list` equals `windows`.

Window matching rules: `--hwnd` has priority; `--title` tries exact title match (case-insensitive) first, then substring; multiple matches prefer the foreground window, otherwise the topmost in z-order.

### Mouse (all support `--instant` to skip easing and `--fg-title/--fg-hwnd/--fg-process` guards)

| Command | Options & description |
| --- | --- |
| `mouse move` | `--x X --y Y`, or relative `--dx DX --dy DY`. `--duration <ms, default 160>`, `--steps <n>`; human-like eased trajectory by default; `--instant` jumps directly. |
| `mouse click` | Optional `--x --y` (move there first); `--button left|right|middle` (default left); `--count <default 1, max 10>`; `--interval <multi-click gap ms, default 90>`; `--modifiers "ctrl,shift"` (hold modifiers while clicking); `--duration <move duration ms>`. |
| `mouse doubleclick` / `rightclick` / `middleclick` | Shortcut aliases (equal to click --count 2 / --button right / --button middle). |
| `mouse down` / `mouse up` | `--button`, optional `--x --y` to position first. For custom gestures such as press-and-drag (always pair them). |
| `mouse drag` | `--from "x,y" --to "x,y"`, or a path `--points "x1,y1;x2,y2;..."`; `--button left`; `--duration <total ms, default 520>`; `--steps`; `--modifiers`. Guarantees button release. |
| `mouse scroll` | `--direction up|down|left|right` + `--clicks <notches, default 3>`, or `--amount <±notches, positive=up/right>`; optional `--x --y` to move first. |
| `mouse position` (alias `pos`) | Return the current cursor coordinates. |

### Keyboard (all support `--fg-title/--fg-hwnd/--fg-process`)

- `key press <combo>` (e.g., `ctrl+c`, `ctrl+shift+esc`, `alt+tab`, `win+r`, `enter`, `esc`, `f5`). Modifiers: `ctrl`/`alt`/`shift`/`win` (also `lctrl/rctrl/lshift/...`).
- `key down <key>` / `key up <key>`: hold or release a single key.
- `key type --text "text"` or `--text-file <UTF-8 file>`: type arbitrary Unicode text (newline → Enter, Tab → Tab). `--method unicode` (default, per-character Unicode injection) or `--method paste` (write clipboard then Ctrl+V; restores the previous text clipboard by default, `--keep-clipboard` keeps the pasted text); `--interval <ms between chars, default 4>`.

Key names (case-insensitive): `a`–`z`, `0`–`9`, `f1`–`f24`, `enter`/`return`, `tab`, `esc`/`escape`, `space`, `backspace`/`back`, `delete`/`del`, `insert`, `home`, `end`, `pageup`/`pgup`, `pagedown`/`pgdn`, `up`/`down`/`left`/`right`, `capslock`, `numlock`, `scrolllock`, `printscreen`, `pause`, `apps`/`menu`, `win`, `ctrl`, `alt`, `shift`, `numpad0`–`numpad9`, `volumeup`/`volumedown`/`mute`, `playpause`/`nexttrack`/`prevtrack`, `browserback`/`browserforward`/`browserrefresh`/`browserhome`, symbol keys `-` `=` `[` `]` `\` `;` `'` `,` `.` `/` `` ` `` (plus aliases such as `minus`/`plus`/`comma`/`period`/`slash`). For the `+` key inside a combo write `ctrl+plus` or `ctrl++`.

Common shortcuts: `ctrl+a` select all, `ctrl+c` copy, `ctrl+v` paste, `ctrl+x` cut, `ctrl+z` undo, `ctrl+s` save, `ctrl+f` find, `ctrl+home`/`ctrl+end` start/end, `ctrl+shift+end` select to end, `alt+tab` switch windows, `alt+f4` close window, `win+d` show desktop, `win+e` open Explorer, `win+r` run, `enter`, `esc`, `tab`.

### Clipboard

- `clipboard get [--format text|image|files] [--out <image path>]`: text returns `has_text,text,length,available_formats`; image returns `has_image,path,width,height`; files returns `files[]`.
- `clipboard set --text "..."` / `--text-file <file>` / `--image <image path>`.
- `clipboard clear`.

### UI Automation actions

- `uia click [selector] [--pattern auto|invoke|toggle|select|expand|collapse]` (aliases `invoke/toggle/select/expand/collapse`). `auto` tries Invoke → Toggle → SelectionItem → ExpandCollapse → LegacyIAccessible in order, then falls back to a mouse click on the element center (foreground guard required). Returns `via` indicating the actual method (`Invoke`, `Toggle`, `mouse_click_center`, …).
- `uia set [selector] --text "..." | --text-file <file>`: set the value via ValuePattern; returns `previous,value,matched`.
- `uia focus [selector]`: SetFocus; returns `focused`.
- `uia text [scope options]`: see Observation.

### Wait / App / Process / Batch

- `wait --ms <ms>`: sleep (≤600000).
- `wait --window <title substring>` (or `--title`, optionally with `--process`) `--timeout <ms, default 10000> --interval <ms, default 150>`: poll until the window appears; returns `window`; timeout gives `TIMEOUT`.
- `wait --pixel x,y --color RRGGBB --tolerance <default 12> --timeout <default 5000> --interval <default 150>`: wait for a pixel color match; timeout returns `TIMEOUT` and `last_color`.
- `app list [--filter <text>]`: scan Start Menu shortcuts; returns `name,target,args,shortcut,ext`.
- `app launch --name <app>` (Start Menu name/substring, then PATH) or `--path <full path>` or `--shell <URI, e.g. ms-settings:>`; optional `--args "..."`, `--cwd <dir>`. Returns `launched,target,name,pid`.
- `process list [--filter <text>] [--all-processes]`: list processes with main windows (`--all-processes` includes windowless): `pid,name,title,memory_mb`.
- `batch --file <JSON path> [--continue-on-error]`: execute commands from a JSON array sequentially; returns `count,results[]`; on failure returns `ok:false,failed_index,results`.

## Error Codes

| code | Meaning & handling |
| --- | --- |
| `OUT_OF_SCREEN` | Coordinates outside `info.virtual_screen`; re-check the screen and coordinate mapping. |
| `FOREGROUND_MISMATCH` | Foreground guard failed (focus was stolen). Re-run `info` / `window activate`, confirm the foreground window, then retry. |
| `ACTIVATE_FAILED` | Window cannot be brought to foreground (error JSON includes `window` and `foreground`). Check for modal dialogs or elevated windows blocking it. |
| `AMBIGUOUS_ELEMENT` | UIA selector matched multiple elements; `candidates[]` returned. Use `--nth` or a tighter name/aid/role. |
| `AMBIGUOUS_APP` | `app launch --name` matched multiple Start Menu entries; `candidates[]` returned. Use `--path` or the exact name. |
| `TIMEOUT` | `wait` timed out; window/pixel did not reach the expected state — re-observe the screen. |

Other failures: `{"ok":false,"error":"...","type":"..."}`. Argument errors explicitly name the missing option; never treat a failure as success and continue.

## Typical Workflows

### 1) See the current screen

```powershell
& $dc info
$shot = (& $dc screenshot) | ConvertFrom-Json
# inspect $shot.path with the Read tool
$ocr = (& $dc ocr --image $shot.path --upscale 2) | ConvertFrom-Json
$ocr.lines | ForEach-Object { "$($_.compact) -> ($([int]$_.cx),$([int]$_.cy))" }
```

### 2) Click / fill forms through UIA controls (preferred, coordinate-free)

```powershell
& $dc uia tree --title "Target window title" --interactive-only --max-elements 80
& $dc uia click --title "Target window title" --name "Sign in"
& $dc uia set --title "Target window title" --automation-id "username" --text "hello"
```

### 3) Coordinate click / click after OCR (remember the foreground guard)

```powershell
& $dc window activate --title "Target window title"
& $dc mouse click --x 640 --y 420 --fg-title "Target window title"
```

### 4) Replace text in an input box

```powershell
& $dc window activate --title "Target window title"
& $dc uia focus --title "Target window title" --automation-id "inputBox"
& $dc key press ctrl+a --fg-title "Target window title"
& $dc key type --text "New content" --fg-title "Target window title"
# If ctrl+a does not work:
# & $dc key press ctrl+home --fg-title "Target window title"
# & $dc key press ctrl+shift+end --fg-title "Target window title"
# & $dc key type --text "New content" --fg-title "Target window title"
& $dc uia text --title "Target window title"
```

### 5) Open an app and wait for its window

```powershell
& $dc app launch --name "Notepad"
& $dc wait --window "Notepad" --timeout 10000
& $dc window activate --title "Notepad"
```

### 6) Use batch for complex flows (recommended)

Write the steps to a UTF-8 JSON file `steps.json`:

```json
[
  ["window", "activate", "--title", "Target window"],
  ["mouse", "click", "--x", "640", "--y", "420", "--fg-title", "Target window"],
  ["wait", "--ms", "300"],
  ["key", "type", "--text", "Hello, world", "--fg-title", "Target window"],
  ["screenshot", "--out", "C:\\temp\\result.png"]
]
```

```powershell
& $dc batch --file steps.json
```

## Execution Boundaries

- If required files are missing or paths do not exist, tell the user and ask them to provide them. Do not scan unrelated folders such as `~/Downloads` or `~/Desktop`, and do not look across devices.
- If required parameters are missing (e.g., target window, text to type, file path), ask the user first; do not guess from location or history.
- If a connector or MCP is unauthorized or missing credentials, guide the user to authorize or configure it. Do not fall back to local shell commands and do not falsely report “tool not launched”.