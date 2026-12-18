# HyperDL

> A Windows download manager for large files, designed for efficient transfers, reliable recovery, and lower memory use.

[English](README.md) | [繁體中文](README.zh-TW.md)

[User guide](docs/user-guides/USER_GUIDE.en.md) ·
[Troubleshooting](docs/user-guides/TROUBLESHOOTING.en.md) ·
[Project structure](docs/PROJECT_STRUCTURE.md) ·
[Documentation index](docs/README.md)

![Windows](https://img.shields.io/badge/Platform-Windows_x64-0078D4)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)
![WPF](https://img.shields.io/badge/UI-WPF-6C2EB9)
![Windows x64](https://img.shields.io/badge/Target-win--x64-0078D4)
![MIT License](https://img.shields.io/badge/License-MIT-green)

## Overview

HyperDL is built with C#, .NET 8, and WPF. It focuses on large files available
through direct HTTP/HTTPS URLs. File types depend on the source and may include
videos, ISO images, archives, EXE and MSI files, and installers.

When a server confirms byte-range support and the file size is known, HyperDL
uses fixed ranges for concurrent downloads. If ranges are unsupported, the
size is unknown, or safe segmentation is not possible, it falls back to a
single connection. Data is streamed to disk using bounded buffers; the
complete file or a complete segment is not loaded into memory.

Segmented jobs use one `.part` file and SQLite job records. Low RAM mode
reduces the buffer size used by each worker. Actual memory use also depends on
the number of active workers, files, the operating system, and other running
software. More connections do not necessarily improve speed; server limits,
the ISP, Wi-Fi, the network adapter, latency, and disk performance all affect
results.

HyperDL is an independently developed open-source project created by
**Kerby Chow**. It is not an official version of Internet Download Manager,
Motrix, or any other download manager, and does not include their source code,
trademarks, or official assets.

## Project Status

> **v1.4.1 is a correctness update.** The v1.4.0 updater could not see newer
> releases because the .NET SDK appends `+<commit>` to the application version.
> Users on v1.4.0 must install v1.4.1 manually once. This release also fixes the
> case where declining an update could still launch the installer on exit, and
> fixes a single-connection download reappearing after restart.

- ✅ Complete: Dynamic segmentation (cooperative split) for eligible range-supported files ≥ 64 MiB (default on, configurable).
- ✅ Complete: Buffer modes (`Auto`, `Low RAM`/`LowRam`, `Balanced`, `Fast`), global 64 MiB budget, per-download overrides.
- ✅ Complete: Retry with backoff/jitter, idle-timeout protection, `If-Range` on resume, source-change detection.
- ✅ Complete: Disk space preflight and FAT32 4 GB limit checks with localized errors.
- ✅ Complete: Per-engine bandwidth limiter, per-host/global connection limits, concurrency gate.
- ✅ Complete: Pending queue persistence, auto-resume on startup, graceful shutdown checkpointing.
- ✅ Complete: Bilingual UI (English / 繁體中文) with runtime language switching, resource-based localization.
- ✅ Complete: Chrome/Edge extension bridge via native messaging, with `hyperdl://` protocol fallback, CLI/single-instance IPC.
- ✅ Complete: Multi-select, context menu, search/filter, clear completed, edit URL, delete files, open logs.
- ✅ Complete: System tray (minimize-to-tray), download notifications, opt-in clipboard monitoring, and an optional shutdown prompt when the queue finishes.
- ✅ Complete: SHA-256 hashing with verify/copy actions, per-segment progress bars, scheduled downloads, optional HTTP/2, and a startup update check.
- ✅ Complete: Opt-out automatic update download, SHA-256 verification, explicit install confirmation, and an update-consent flow that never installs after "No".

Statuses describe the current code and tests, not a promise to deliver planned features.

## ✨ Features

- Windows WPF download list, job status, and history.
- Direct HTTP/HTTPS URL validation and range probing.
- Validation of `206 Partial Content`, `Content-Range`, requested ranges, and response lengths.
- Fixed-range concurrent downloads when eligible; otherwise, single-connection streaming.
- Auto and 1, 2, 4, 8, 16, 32, or 64 connection choices, subject to a minimum segment size.
- `RandomAccess.WriteAsync` writes segments to their offsets in one `.part` file.
- Pause, Resume, and Cancel for eligible segmented jobs.
- A fresh source probe before Resume, comparing file size, ETag, Last-Modified, and range support.
- SQLite download and segment metadata, with recoverable jobs loaded at startup.
- Progress, speed, ETA, file information, and segment status display.
- Buffer modes (`Auto`, `Low RAM`, `Balanced`, `Fast`) and a global active-connection limit.
- Filename sanitization, Windows reserved-name handling, and a safe fallback name.
- System tray with minimize-to-tray, download notifications, opt-in clipboard URL monitoring, and an optional shutdown prompt when the queue finishes.
- SHA-256 hashing of finished downloads with verify and copy actions; optional HTTP/2 negotiation (off by default); scheduled start times; per-segment progress bars; startup update check; verified automatic update download with explicit install consent.
- xUnit tests, win-x64 self-contained publishing, and an Inno Setup 6 installer.

## Development Status

| Feature | Status | Notes |
|---|---|---|
| HTTP/HTTPS | ✅ Complete | Direct HTTP or HTTPS file URLs only. |
| HTTP Range | ✅ Complete | Probe and download responses validate partial content and range information. |
| Single-connection fallback | ✅ Complete | Streams data when ranges are unsupported or size is unknown. |
| Auto mode | ✅ Complete | Chooses a target connection count by file size, then applies range and minimum-segment limits. |
| Fixed connection modes | ✅ Complete | Offers 1, 2, 4, 8, 16, 32, or 64. |
| Pause / Resume | ✅ Complete | For segmented jobs with known size and confirmed range support. |
| Cancel | ✅ Complete | Cancelling stops the job and keeps the `.part` file; a cancelled segmented job stays resumable from the list. |
| SQLite recovery | ✅ Complete | Saves download and segment state; eligible interrupted jobs are marked Recoverable. |
| Low RAM | ✅ Complete | Legacy switch that maps to the `LowRam` buffer mode (64 KiB worker buffer). |
| Installer | ✅ Complete | Inno Setup definition and build script; Inno Setup 6 is required to compile. |
| FTP / FTPS | ❌ Not supported | No FTP/FTPS client is implemented. |
| BitTorrent | ❌ Not supported | Torrent and magnet downloads are unsupported. |
| Automatic updates | ✅ Complete | Downloads the latest GitHub release, verifies SHA-256, and installs only after explicit confirmation; a declined update is deleted and never launched later. |
| Dynamic segmentation | ✅ Complete | Cooperative split for eligible files ≥ 64 MiB (configurable). |
| Buffer modes | ✅ Complete | `Auto` / `LowRam` / `Balanced` / `Fast` with 64 MiB global budget. |
| Browser integration | ✅ Complete | Chrome/Edge native messaging + `hyperdl://` protocol fallback. |
| Localization | ✅ Complete | English and 繁體中文 (runtime switchable). |
| System tray & notifications | ✅ Complete | Minimize to tray, balloon notifications, opt-in clipboard monitoring, optional shutdown prompt. |
| SHA-256 & scheduling | ✅ Complete | Post-download hashing with verify/copy, scheduled start times, optional HTTP/2, update check. |

## Memory-efficient Design

Downloads are streamed:

```text
Network stream → bounded worker buffer → file on disk
```

HyperDL does not load a complete file or segment into RAM and does not use a
large `MemoryStream` to hold a download. Buffer sizes are determined by the
selected buffer mode (`Auto`, `LowRam`, `Balanced`, or `Fast`) and are limited
by a global 64 MiB network-buffer budget. Active worker counts and other system
activity also affect memory, so no fixed total-RAM limit is promised.

## Connection Modes

Available choices are Auto, 1, 2, 4, 8, 16, 32, and 64. Auto uses the known
file size to select a target:

| File size | Auto target |
|---|---:|
| Less than 8 MiB | 1 |
| 8 MiB to less than 32 MiB | 2 |
| 32 MiB to less than 128 MiB | 4 |
| 128 MiB to less than 1 GiB | 8 |
| 1 GiB to less than 8 GiB | 16 |
| 8 GiB to less than 32 GiB | 32 |
| 32 GiB or larger | 64 |

Auto values are targets, not guarantees. Range support must be confirmed, the
file size must be known, and each segment must meet the 4 MiB
`MinimumSegmentSize`; otherwise, HyperDL reduces the segment count or uses one
connection. Auto is a sensible everyday choice. More connections may cause
server throttling, HTTP 429 responses, or lower speeds.

## Crash Recovery

For segmented jobs, the original and final URLs, paths, file size, status,
source validators, and segment offsets are stored in
`%LOCALAPPDATA%\HyperDL\hyperdl.db`. Active jobs are checkpointed about every
two seconds and when their state changes.

```text
Downloading → .part + SQLite checkpoint → application restart
            → Recoverable → user selects Resume
```

If "Resume unfinished downloads on startup" is enabled in Settings (the
default), HyperDL resumes paused and interrupted jobs automatically when it
starts. Before resuming, HyperDL checks the
`.part` length, probes the source again, and compares file size, ETag,
Last-Modified, and range support. Resume is stopped if compatibility cannot be
confirmed. When a server provides no comparable validators, not every remote
content change can be detected.

SQLite stores checkpoint offsets; it is not synchronously updated for every
buffer. Data written after the last checkpoint may need to be downloaded
again after an unexpected termination.

## Download

Download the latest release from the project's GitHub Releases page. The
recommended file for most users is the versioned Setup
(`HyperDL_1.4.1_Setup.exe`). To update an existing installation, download and
run the latest Setup.

1. Download `HyperDL_1.4.1_Setup.exe` from the project's GitHub Releases page.
2. Optionally download `HyperDL_1.4.1_win-x64_portable.zip` from the same release for a portable, no-install copy.
3. Each release ships a `SHA256SUMS.txt` file. Calculate the local file hash in PowerShell and compare it to that trusted checksum:

   ```powershell
   Get-FileHash .\HyperDL_1.4.1_Setup.exe -Algorithm SHA256
   ```

4. Do not download the installer from an unknown third-party site. If no release checksum is provided, a locally calculated hash is not an independent verification source.

The installer may not be code-signed, so Windows SmartScreen may show a
warning. Check the official release page and a trusted SHA-256 value before
deciding whether to run the file; do not bypass warnings blindly.

## Installation

### Using the installer

1. Download `HyperDL_1.4.1_Setup.exe` from the official release.
2. Double-click the installer.
3. Review the setup information and choose an install folder. The default is `%LOCALAPPDATA%\Programs\HyperDL`.
4. Choose whether to create a desktop shortcut.
5. Select Install.
6. On the completion page, choose Launch HyperDL or start it from the Start Menu.

This is a per-user installation and normally does not require administrator
privileges. The Start Menu includes HyperDL and Uninstall HyperDL; Windows
Installed Apps also lists HyperDL.

### Portable / ZIP version

Releases include a portable ZIP (`HyperDL_<version>_win-x64_portable.zip`)
built by the GitHub Release workflow from the same self-contained publish
output. Extract it anywhere and run `HyperDL.exe`; no installation is
required.

## First Launch

1. Start HyperDL from the desktop shortcut, Start Menu, or installation folder.
2. Review the legal-use notice shown on the first launch.
3. Open Settings and confirm the download folder, connection count, maximum concurrent downloads, and buffer mode.
4. The default download folder is `%USERPROFILE%\Downloads`; change it in Settings if needed.
5. Download history and settings are stored under `%LOCALAPPDATA%\HyperDL`.

## Usage

### Adding a download

1. Launch HyperDL.
2. Enter a direct HTTP or HTTPS file URL in the URL field.
3. Confirm the download folder in Settings. Open Download Folder opens the selected job's folder or the default folder.
4. Choose Auto or a fixed connection count.
5. Select Add download.
6. The list and detail area show the filename, size, progress, speed, ETA, status, and connection count.

HyperDL accepts direct HTTP/HTTPS file URLs. It does not parse download
buttons or sign-in workflows from web pages.

### Connection modes

Choices are Auto, 1, 2, 4, 8, 16, 32, and 64. Auto selects a target by file
size, subject to confirmed range support, known file size, and the minimum
segment size. Auto is a sensible default. More connections do not guarantee
higher speed and may lead to HTTP 429 responses, throttling, or connection
errors.

### Pause and Resume

Pause and Resume are available only for segmented downloads with a known size
and server range support. Pause stops active workers and keeps the `.part`
file and each segment's downloaded offset. Before Resume, HyperDL probes the
source again and compares file size, ETag, Last-Modified, and range support.
It refuses to resume if compatibility cannot be confirmed, to avoid mixing
different file versions. The single-connection fallback cannot be paused or
resumed.

### Cancel

Cancel stops the current download. The `.part` file is kept, and a cancelled
segmented job stays in the list where it can be resumed later. To remove a
job together with its downloaded and partial data, use
`Delete file and remove` and confirm the deletion.

### System tray and notifications

Closing or minimizing HyperDL hides it to the notification tray when
"Minimize to the system tray" is enabled (the default). Double-click the
tray icon to restore the window; the tray menu offers pause all, resume all,
and a real exit. Completed and failed downloads raise a notification when
"Show download notifications" is enabled.

Clipboard monitoring is opt-in (off by default): when enabled, copying a
direct HTTP/HTTPS URL fills the URL box, where Enter adds the download; the
"Paste" button does the same on demand. When "Offer to shut down Windows
when the queue finishes" is enabled and every queued download has finished,
HyperDL asks for confirmation before shutting Windows down; the shutdown can
be cancelled with `shutdown /a`.

### `.part` files

A `.part` file contains incomplete data or data awaiting validation. Do not
rename it manually to the final filename. After checking the ranges, segment
states, and file length, HyperDL renames it to the final file.
Pausing or cancelling a segmented download retains its `.part` file; manually
deleting the file invalidates recovery for that job.

### Crash recovery

Segmented downloads use `.part` for file data and SQLite for URLs, destination
paths, status, and segment offsets. With auto-resume enabled (the default),
paused and interrupted jobs resume automatically on startup; otherwise select
a Recoverable job from the list and choose Resume.
The source is probed again before resuming. Normal uninstall does not
automatically delete SQLite or `.part` data.

### Opening the download folder

Select a job in the list and choose Open Download Folder. If no job is
selected, HyperDL opens the default folder from Settings. You can also browse
to a custom destination in File Explorer.

## Uninstallation

Inno Setup manages the real uninstaller created during installation. Its
filename is selected by the installer and may commonly be `unins000.exe`;
do not assume a fixed name or rename it.

### Method 1: Windows Settings

1. Open Windows Settings.
2. Go to Apps, then Installed apps.
3. Find HyperDL.
4. Select Uninstall and confirm.

### Method 2: Start Menu

1. Open Start and find HyperDL.
2. Select Uninstall HyperDL.
3. Confirm and follow the prompts.

### Method 3: Installation folder

You may run the Inno Setup-managed uninstaller from the HyperDL installation
folder. Its name is managed by Inno Setup and may be `unins000.exe`, but is
not guaranteed to be fixed. Windows Settings or the Start Menu shortcut is
recommended.

### What a normal uninstall keeps

A normal uninstall keeps downloaded files and local data to avoid accidental
data loss, including:

- Completed user downloads.
- Incomplete `.part` files outside the installation directory.
- The database, settings, download history, and recovery metadata in `%LOCALAPPDATA%\HyperDL`.
- User-selected download folders.

Uninstall removes application files from the installation directory, HyperDL
shortcuts, and the Windows uninstall registration. Do not store personal
downloads in the program installation directory; that directory is removed
with the application.

### Removing all local data

Only do this if you intend to delete local settings and download history:

1. Make sure important downloads are complete or backed up.
2. Uninstall HyperDL normally using one of the methods above.
3. Close HyperDL.
4. Enter `%LOCALAPPDATA%` in File Explorer, locate the `HyperDL` folder, and remove it manually.
5. If you also want to remove `.part` files in download folders, review and select each file manually.

Deleting `%LOCALAPPDATA%\HyperDL` removes download history, settings, and
recovery metadata. Deleting a `.part` file removes the ability to resume that
download. HyperDL does not automatically remove this user data.

## Building from source

### Requirements

- Windows 10/11 x64.
- .NET 8 SDK x64.
- Visual Studio with the .NET Desktop Development workload, or a compatible editor.
- PowerShell.
- Inno Setup 6 (only to compile the installer).

After obtaining the source, open PowerShell in the HyperDL project root
(the folder containing `HyperDL.sln` and `HyperDL.csproj`) and run:

```powershell
& "C:\Program Files\dotnet\dotnet.exe" restore HyperDL.sln
& "C:\Program Files\dotnet\dotnet.exe" build HyperDL.sln -c Release
& "C:\Program Files\dotnet\dotnet.exe" test HyperDL.sln -c Release --no-build
```

In Visual Studio, open `HyperDL.sln` and set HyperDL as the startup project.

### Run the application

```powershell
& "C:\Program Files\dotnet\dotnet.exe" run --project HyperDL.csproj
```

## Publishing and building the installer

### Windows x64 publish

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

The script restores, builds Release, runs Release tests, then publishes
`win-x64` self-contained output with trimming disabled. The application is
written to `artifacts\publish\HyperDL\`; the executable is `HyperDL.exe`.

### Build Setup

Install Inno Setup 6, then run from the project root:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1
```

The script runs the publish flow, locates the Inno Setup compiler, and builds
the installer. Output is `installer\Output\HyperDL_Setup.exe`; the script
prints the file size and SHA-256. To run static checks on an existing
installer:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\test-installer.ps1
```

The installer uses the per-user location `%LOCALAPPDATA%\Programs\HyperDL`
and normally requires no administrator rights. The generated Setup is not
code-signed; verify release files and checksums before distribution.

## 🔧 Tech Stack

| Area | Technology |
|---|---|
| Desktop UI | WPF / XAML |
| Language | C# |
| Framework | .NET 8 |
| Networking | `HttpClient` |
| Async I/O | `async` / `await` / `Task` |
| Segmented writes | `System.IO.RandomAccess` |
| Persistence | Microsoft.Data.Sqlite |
| Testing | xUnit |
| Publishing | `dotnet publish` |
| Installer | Inno Setup 6 |
| Target | Windows x64 |

## Testing

The most recent recorded run (2026-11-11) completed with
**237 passed and 0 failed**. The Release build completed with **0 errors and
0 warnings**. These results are from this run and do not guarantee results
for other branches or future changes.

Automated coverage includes URL scheme validation, filename sanitization,
HTTP Range probing, Partial Content / `Content-Range`, segment boundaries,
connection planning, worker errors and cancellation, Pause/Resume offsets,
SQLite transactions, recovery state, the global connection limiter (including
100-waiter capacity and cancellation), the segment scheduler (split
correctness, minimum tail, caps, coverage validation), the bandwidth limiter
(aggregate rate), the disk space guard (FAT32 limits, reserve math), the
download manager (queue, duplicate detection, pause/resume offsets, removal,
concurrency limits, single-connection completion persistence), destination
path reservation, update-version parsing (including `+<commit>` metadata),
update consent/install gating, retry classification for local file failures,
native extension-ID validation, settings-to-engine mapping, and localization
string-table parity.
Installation and uninstall checks are listed in
[docs/testing/INSTALL_UNINSTALL_TEST_CHECKLIST.md](docs/testing/INSTALL_UNINSTALL_TEST_CHECKLIST.md)
and require manual testing in an isolated Windows environment.

## Issue reports and contributions

Use the GitHub issue tracker to report problems and include the HyperDL
version, Windows version, reproduction steps, and error details without
secrets. Do not post passwords, tokens, cookies, private URLs, or personal
files.

See [CONTRIBUTING.md](CONTRIBUTING.md) for contribution guidance and
[SECURITY.md](SECURITY.md) for security reporting.

## Security & Legal Use

- Download only content you are authorized to obtain and follow applicable terms and laws.
- DRM circumvention, paid-video decryption, and extraction from protected streams are not supported.
- HyperDL does not provide arbitrary command execution or download and run remote scripts.
- Downloaded EXE, MSI, BAT, CMD, PS1, and other files are not automatically executed by the download flow.
- A successful transfer does not prove a file is safe; verify its source and scan it with appropriate security tools.
- High connection counts can increase server load, trigger throttling, or reduce speed.

## Privacy

The download database is `%LOCALAPPDATA%\HyperDL\hyperdl.db`, and settings
are stored in `%LOCALAPPDATA%\HyperDL\settings.json`. The database contains
download URLs, destination paths, filenames, progress, and source validators;
download contents are written to the destination and `.part` file.

If a URL path or query string contains sensitive data, it may be saved in the
local database. Do not use URLs containing secrets. Normal uninstall keeps
`%LOCALAPPDATA%\HyperDL`, user downloads, and `.part` files outside the
installation directory. See “Removing all local data” for manual cleanup.

## Known Limitations

- Windows x64 and direct HTTP/HTTPS file URLs only.
- Some servers do not support ranges; those downloads use one connection, which cannot be paused and resumed.
- Completed single-connection downloads are not kept in the persistent history after a restart (their partial/session state is not resumable). This is tracked for the v1.5 history schema.
- Dynamic splitting applies to eligible range-supported downloads; the single-connection fallback uses one fixed stream.
- More connections do not guarantee higher speed; servers may throttle, reject requests, or reduce throughput.
- Source-change detection depends on server-provided file size, ETag, Last-Modified, and similar information.
- FTP/FTPS, BitTorrent, and a full multi-job scheduler are unsupported.
- Automatic updates use GitHub release checksums and the platform TLS trust store; the installer is not Authenticode-signed. A compromised GitHub release could therefore replace both the installer and its checksum.
- Unsigned executables or installers may trigger Windows SmartScreen.

## Roadmap

- [x] M0: Safety net, baseline, logging/CI foundations
- [x] M1: Reliability (retry, idle timeout, If-Range, source-change, buffer modes, disk checks, DB WAL/UPSERT, pending queue)
- [x] M2: Dynamic segmentation (scheduler, cooperative split, validation, adaptive)
- [x] M3: Usability + bilingual UI (multi-download, multi-select, search/filter, context menu, edit URL, delete, logs)
- [x] M4: Chrome extension bridge, protocol registration, publish/installer/CI updates
- [x] M5 (v1.2): system tray, download notifications, opt-in clipboard monitoring, shutdown prompt
- [x] M6 (v1.3): SHA-256 verification, extension parameters, segment bars, update check, HTTP/2 option, scheduling
- [x] M7 (v1.4): auto-update, CLI commands with JSON responses, native messaging, dark theme, settings import/export, queue drag reorder
- [x] M7.1 (v1.4.1): update-version and install-consent fixes, single-download persistence fix, path/limiter/settings reliability fixes
- [ ] M8: MVVM toolkit, connection warm-up, mirrors (see ROADMAP.md)

## 📜 License

HyperDL is licensed under the MIT License. Copyright © 2026 Kerby Chow.
See [LICENSE](LICENSE) for the full terms and
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for third-party license information.
