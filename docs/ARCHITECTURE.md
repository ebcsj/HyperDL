# HyperDL architecture

This English-language note describes the current implementation, not a future
design. HyperDL is a Windows WPF desktop application. Its UI coordinates
download jobs, while the `HyperDL.Core` namespace owns URL validation, HTTP
probing, segmentation, file writes, progress reporting, settings, and recovery
metadata. These related types remain together rather than creating folders
with only one or two files.

## Download flow

```mermaid
flowchart TD
    A[User enters HTTP or HTTPS URL] --> B[Validate URL scheme]
    B --> C[Probe with bytes=0-0]
    C --> D{Valid 206 and known positive length?}
    D -- Yes --> E[Choose fixed byte ranges]
    E --> F[Fetch ranges with bounded buffers]
    F --> G[RandomAccess writes to .part]
    G --> H[Persist segment checkpoints in SQLite]
    H --> I[Verify segments and file length]
    I --> J[Rename .part to final file]
    D -- No --> K[Single-connection streaming fallback]
    K --> L[Stream response to .part]
    L --> M[Verify Content-Length when provided]
    M --> J
```

1. `MainWindow` accepts a direct HTTP/HTTPS file URL and uses
   `DownloadUrlValidator` to reject unsupported schemes.
2. `HttpProbe` requests byte zero and only marks range support when the server
   returns a valid `206 Partial Content` response and matching `Content-Range`.
3. `DownloadEngine` uses one streaming connection when range support or a known
   positive file size is unavailable. Otherwise, it builds a fixed segment
   layout before starting the workers.
4. Each worker reads into a bounded buffer and writes directly to the temporary
   file. Segment workers use `RandomAccess.WriteAsync` at the segment offset;
   the fallback uses sequential `FileStream` writes.
5. Completion validates the received data, computes the file's SHA-256, and
   moves the `.part` file to its final path. It does not launch the downloaded
   file; the hash is exposed for user verification and copying.

## Segment and connection policy

- Supported connection choices are Auto, 1, 2, 4, 8, 16, 32, and 64.
- Auto selects a target from the known file size. The actual count is reduced
  when the file cannot provide that many segments of at least 4 MiB each.
- The application shares a global connection limiter across active workers;
  when the limit is reached, waiters park event-driven until a lease is
  released.
- Requests use strict HTTP/1.1 by default; an experimental setting allows
  HTTP/2 negotiation (`UseHttp2`, off by default).
- Queued jobs can carry a future start time; scheduled jobs park before
  acquiring a concurrency lease and re-arm daily for far-future schedules.
- The initial range layout is persisted. When dynamic segmentation is enabled,
  idle workers can split large in-flight ranges, and the resulting segment map
  is persisted with the session.
- A server that rejects or does not reliably confirm ranges uses the
  single-connection fallback. Pause and resume are available only to the
  persisted segmented-download path.

## Memory and disk

Network data is read in bounded buffers and written to disk incrementally.
HyperDL does not place a complete file or segment in a `MemoryStream`. The
buffer size follows the selected buffer mode (`Auto`, `LowRam`, `Balanced`, or
`Fast`) and stays inside a global 64 MiB network-buffer budget. Actual process
memory also depends on the runtime, UI, SQLite, and active workers, so these
buffer sizes are not a total-memory guarantee.

Incomplete segmented downloads use a `.part` file sized for the known source.
Segment offsets and checkpoints are stored separately in SQLite; the database
does not contain downloaded file bytes. A successful job renames the temporary
file to its final name.

## Persistence and recovery

The database is stored at `%LOCALAPPDATA%\HyperDL\hyperdl.db`; settings are
stored at `%LOCALAPPDATA%\HyperDL\settings.json`. Database records include
download metadata and segment offsets. At startup, interrupted downloading
records are marked recoverable. Before resuming, HyperDL probes the source
again and checks available file size, ETag, Last-Modified, and range
information to avoid joining data from a changed source.

Unknown-length or non-range fallback downloads are not persisted as resumable
sessions. Pause/resume and crash recovery are therefore not available for that
path.

## Shell integration

- The UI supports three-state theming (`System`, `Light`, `Dark`) via
  `ThemeManager`, `Themes/Light.xaml`, `Themes/Dark.xaml`, and
  `Themes/Controls.xaml`, listening to live Windows `AppsUseLightTheme`
  changes and rendering modal prompts through `ThemedDialog`.
- The main window exposes Windows taskbar progress (`TaskbarItemInfo`),
  drag-and-drop HTTP/HTTPS URL adding, and hides into the notification tray when
  `MinimizeToTray` is enabled (the default); the tray menu restores the
  window and offers pause all, resume all, and a real exit.
- Job completion and failure raise tray balloon notifications when
  `ShowNotifications` is enabled (the default).
- Clipboard URL monitoring is opt-in (`ClipboardMonitoring`, off by
  default): a newly copied direct HTTP/HTTPS URL fills the URL box; no
  clipboard content leaves the machine.
- When `ShutdownWhenComplete` is enabled and every queued download has
  finished, HyperDL asks for confirmation before shutting Windows down.
- The Chrome extension supports EN/zh-TW UI, native-messaging ping checks,
  `hyperdl://` fallback for manual sends, and opt-in browser download
  auto-takeover (`chrome.downloads.onCreated` over native messaging only,
  resuming Chrome's download on failure). Optional `filename` / `name` values
  are preserved past `HttpProbe`; native host registration validates the
  extension ID and writes a manifest for Chrome and Edge. The extension only
  hands over direct HTTP/HTTPS URLs.

## Updates

- The update check compares the GitHub release tag with the application
  version. Build metadata (`+<commit>`) is ignored for precedence.
- The installer and `SHA256SUMS.txt` are downloaded from an HTTPS GitHub
  release into a unique temporary directory. The installer hash is verified
  before and immediately before launch.
- A downloaded update is only run after explicit confirmation. Declining
  deletes the installer, records the skipped tag, and cannot be reversed by
  closing the application.
- A downloaded update does not hold a download slot and is independent of the
  download queue.

## Current boundaries

- Supported network schemes: HTTP and HTTPS direct-file URLs.
- Not implemented: FTP/FTPS, BitTorrent, silent updates, and DRM or
  access-control bypass.
- Downloads and settings belong to the user; normal application uninstall
  does not remove download folders or `%LOCALAPPDATA%\HyperDL`.

See [the supported protocol notes](reference/PROTOCOLS.md),
[the threat model](reference/THREAT_MODEL.md), and the
[user guide](user-guides/USER_GUIDE.en.md). Traditional Chinese:
[架構說明](ARCHITECTURE.zh-TW.md).
