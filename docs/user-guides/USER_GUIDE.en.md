# HyperDL User Guide

[繁體中文](USER_GUIDE.md) | [English](USER_GUIDE.en.md)

HyperDL is a Windows desktop download manager for direct HTTP and HTTPS file
URLs. It does not extract protected streams from video services or launch
downloaded files automatically.

## Install and launch

1. Obtain HyperDL Setup only from a source you trust.
2. Run `HyperDL_Setup.exe` and follow the Setup prompts. Administrator
   privileges are not required. The installer is currently unsigned.
3. Start HyperDL from the Start Menu.
4. To run from source, install the .NET 8 SDK on Windows x64 and run this from
   the project root:

   ```powershell
   dotnet run --project HyperDL.csproj
   ```

## Start a download

1. Enter a complete direct-file `http://` or `https://` URL in the `URL` field.
   Web pages, FTP URLs, magnet links, and protected content requiring browser
   authentication are not supported.
2. Choose `Auto` or a connection count. Auto selects a target from the known
   file size. If the server does not support byte ranges, the size is unknown,
   or the file is too small, HyperDL uses a single connection.
3. Select `Add download`. HyperDL probes the server before downloading.
4. Check the progress area and download list for the file name, size,
   percentage, speed, ETA, status, and connection count. If the server does
   not provide the total length, the total and percentage may be unknown.
5. The completed file is saved to the configured download folder, which
   defaults to the current Windows user's `Downloads` folder. Select a job and
   use `Open folder` to open its containing folder.

HyperDL prefers the file name supplied by the server, or preserves the
sanitized filename passed by the Chrome extension (`filename` / `name`) when
present, then falls back to the URL path and sanitizes unsafe characters. If a
target name already exists, a numbered alternative is used.

## Connections, pause, and cancel

- Available modes are `Auto`, 1, 2, 4, 8, 16, 32, and 64. The actual segment
  count is constrained by file size, server support, and the global connection
  limit. More connections do not guarantee higher speed.
- `Pause` and `Resume` are available only for segmented downloads with
  confirmed range support and a known file size. Before resuming, HyperDL
  checks the source again and refuses to continue if its size or available
  validators indicate that it changed.
- The single-connection fallback has no resumable offsets. Its Pause command
  is disabled; use `Cancel` instead. Cancelling keeps the `.part` file, but a
  single-connection download cannot continue from that data.
- Removing a job from the list keeps its `.part` file. Use
  `Delete file and remove` to delete the job together with its downloaded and
  partial data; confirm the data is no longer needed first.

## Settings and download history

Expand `Settings` to configure the default download folder, Auto/fixed
connection count, maximum concurrent downloads, buffer mode
(`Auto`, `LowRam`, `Balanced`, `Fast`), speed limit, dynamic segmentation, and
language. Buffer sizes stay inside a global 64 MiB network-buffer budget;
they are not a total application memory limit. The maximum
concurrent-download setting controls how many jobs run at the same time.

Settings are stored in `%LOCALAPPDATA%\HyperDL\settings.json`. Metadata for
recoverable segmented downloads is stored in
`%LOCALAPPDATA%\HyperDL\hyperdl.db`; the database does not contain file
contents. Completed single-connection jobs are not retained in the persistent
history after restart in v1.4.1. After an unexpected shutdown, paused and interrupted jobs resume on
startup when auto-resume is enabled (the default); otherwise select a
recoverable job in the list and choose `Resume`. The source is checked again
before resuming. A single-connection download does not create a recoverable
session.

Normal uninstall removes the application but keeps user downloads, `.part`
files, settings, and history under `%LOCALAPPDATA%\HyperDL`. Back up any data
before manually removing it.

## System tray, notifications, and extras

Closing or minimizing HyperDL hides it to the notification tray when the
`Minimize to the system tray` setting is enabled (the default). Double-click
the tray icon to restore the window; the tray menu offers pause all, resume
all, and a real exit.

Completed and failed downloads raise a notification when `Show download
notifications` is enabled. Clipboard monitoring is off by default (opt-in):
when enabled, copying a direct HTTP/HTTPS URL fills the URL box, where Enter
adds the download; the `Paste` button does the same on demand. When `Offer
to shut down Windows when the queue finishes` is enabled and every queued
download has finished, HyperDL asks for confirmation before shutting Windows
down; the shutdown can be cancelled with `shutdown /a`.

## Integrity, scheduling, and extras

- When a download finishes, HyperDL computes its SHA-256 hash. Right-click a
  job and choose `Verify SHA-256…` to enter an expected 64-character
  hexadecimal value; the box starts empty so the app never compares a hash
  with itself. `Copy SHA-256` copies the computed hash.
- Right-click a queued (not yet started) job and choose `Schedule…` to set a
  future start time (`yyyy-MM-dd HH:mm`); leave the box empty to clear the
  schedule. Only jobs that have not started can be scheduled.
- Per-segment progress bars appear in the details panel while a segmented
  download runs.
- `Use HTTP/2` in Settings is experimental and off by default. Buffer mode,
  dynamic segmentation, and HTTP/2 changes apply to new downloads.
- When `Check GitHub for a newer version at startup` is enabled, HyperDL
  compares the latest GitHub release with its own version. With automatic
  update download enabled, it downloads the installer, verifies its SHA-256,
  and asks before installing. Choosing **No** deletes the installer and cannot
  install it later when the app closes. You can run **Check for updates now**
  from Settings at any time.
- v1.4.0 users must install v1.4.1 manually once because the old updater could
  not parse the SDK's `1.4.0+<commit>` version metadata.

## Command line, themes, and maintenance

- `HyperDL.exe --list` prints the download queue as JSON (including a stable
  `statusCode`); `--pause-all`, `--resume-all`, and `--clear-completed` control
  the running instance; `--import <file>` batch-adds URLs (one per line).
  Commands talk to the running instance and print a JSON response in the
  console.
- `Theme` in Settings supports **Follow system**, **Light**, and **Dark**
  (listening to live Windows theme changes); the header also provides a quick
  light/dark toggle button.
- Drag direct HTTP/HTTPS URLs onto the main window to add downloads, and watch
  overall queue progress on the Windows taskbar button.
- `Export settings…` / `Import settings…` in Settings move your
  configuration between machines as JSON.
- Drag rows in the download list to reorder the queue.
- Native messaging & Chrome extension (optional): paste the extension ID shown
  in the extension's options page into Settings and enable `Native messaging` —
  the extension supports English and Traditional Chinese, live ping status,
  editable popup URLs, recent sends, and opt-in **Auto-takeover browser
  downloads** (via native messaging only, resuming Chrome automatically if
  HyperDL is unavailable); the `hyperdl://` protocol keeps working as a
  fallback for manual sends.

## Safe use

Only download content you are authorized to obtain, and follow website terms
and applicable law. Do not put passwords, cookies, or tokens in URLs.
HyperDL does not automatically run downloaded EXE, MSI, BAT, CMD, PS1, or
other files. Verify the source and scan a file with suitable security tools
before opening it.

For help, see [Troubleshooting](TROUBLESHOOTING.en.md) and
[Architecture](../ARCHITECTURE.md).
