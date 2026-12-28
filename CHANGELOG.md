# Changelog

All notable changes to HyperDL. Formats follow the release notes shipped with
each version; tags are published on the
[GitHub Releases page](https://github.com/ebcsj/HyperDL/releases).

## [1.5.0] - 2026-12-04

### Added
- **Full Light / Dark / System theme overhaul**:
  - Expanded `Themes/Light.xaml` and `Themes/Dark.xaml` to 41 aligned brush tokens and moved shared control templates into `Themes/Controls.xaml` (covering `ComboBox`, `CheckBox`, `ContextMenu`, `ScrollBar`, `DataGrid`, `ToolTip`, `Separator`, and indeterminate `ProgressBar`).
  - Added `ThemeManager` with three-state theme selection (`System`, `Light`, `Dark`), live Windows `AppsUseLightTheme` change listening, and a header quick-toggle button (retaining legacy `DarkMode` migration).
  - Replaced `MessageBox.Show` dialogs across the main shell with `ThemedDialog`, added Segoe MDL2 glyphs to toolbar buttons and context menu items, rounded status chips with warning indicators on failed/recoverable rows, search watermark + clear button, Windows taskbar progress (`TaskbarItemInfo`), and grouped sections with fade-in animation in the settings overlay.
- **Chrome extension UI refresh & i18n**:
  - Added `_locales/en` and `_locales/zh_TW` dictionaries plus `i18n.js` with manual language override (`auto` / `en` / `zh-TW`), live native-host ping (`{type: "ping"}`), editable popup URL box, and local recent-sends history (`chrome.storage.local`).
- **Chrome auto-takeover browser downloads (opt-in)**:
  - Added `downloads` and `notifications` permissions, `autoTakeover` (default `false`) and `notifyOnTakeover` (default `true`) settings, quick toggle in the popup, and `chrome.downloads.onCreated` interception via native messaging only (resuming Chrome's download automatically if HyperDL is unavailable).
  - Extended native-messaging (`filename`) and `hyperdl://add` (`name`) contracts through `App.xaml.cs`, `ActivationParser`, `MainWindow`, and `DownloadManager.AddUrl` so Chrome's suggested filename is preserved after HTTP probing.

### Known Limitations
- Auto-takeover does not forward browser cookies or `Referer` headers (`UseCookies = false` in `DownloadEngine`); login-gated or anti-hotlink downloads may fail in HyperDL and require retrying in Chrome.

## [1.4.3] - 2026-11-30

### Fixed
- Selecting a download no longer throws "TwoWay or OneWayToSource binding
  cannot operate on the read-only property 'ActiveConnections'" with the
  unexpected-error dialog. The details panel renders its connections,
  segments, and buffer values through `Run` elements, and `Run.Text` is TwoWay
  by default in WPF, so the three bindings against read-only `DownloadJob`
  properties are now explicitly one-way (same crash class as the v1.4.2
  progress-bar fix; the job-list columns were already covered by the grid's
  `IsReadOnly="True"`).

### Removed
- Dead code with zero verified references: `SegmentScheduler.IncompleteCount`
  and `ProtocolRegistration.IsRegistered()`.

### Housekeeping
- Deleted stale untracked build residue (`.github/artifacts/`,
  `installer/Output/`) and the superseded `RELEASE_NOTES_v1.4.1.md`; history
  remains in this changelog. See `CLEANUP_REPORT_v1.4.3.md`.

## [1.4.2] - 2026-11-28

### Fixed
- The app could not open at all: a plain launch (double-click, protocol
  activation) took the CLI-command branch because the gate checked
  `cli.Command is not null` while `ParseCliCommand` always returns an empty
  (never null) command. Every cold start printed "HyperDL is not running."
  and shut down without ever showing the window. CLI mode is now detected by
  the command text; `--list`/`--pause-all`/`--resume-all`/`--clear-completed`
  and `--import` behave exactly as before.
- An update flow failure no longer destroys a newer update's Ready state: a
  stale failure (for update A) arrived after `Prepare()` had already swapped
  in update B, silently wiping B's pending install.
- A declined or cancelled update can no longer be launched: the consent
  re-check and the installer launch now happen under the same lock, closing
  the window in which a concurrent `Decline()`/`Cancel()` deleted the
  installer while the launch was still about to run.
- IPC `urls` arrays with non-string elements no longer reject the whole
  request; the invalid items are skipped and the valid URLs are still added.
- Rendering the job list no longer throws "TwoWay or OneWayToSource binding
  cannot work on the read-only property 'Percentage'": the progress bar
  bindings are explicitly one-way (RangeBase.Value is TwoWay by default), so
  the startup error dialog is gone and progress bars render their values.
- GitHub Release downloads now ship only the installer
  (`HyperDL_<version>_Setup.exe`) and the Chrome extension ZIP
  (`HyperDL-Chrome.zip`). The portable ZIP was discontinued and
  `SHA256SUMS.txt` covers the two shipped assets.

## [1.4.1] - 2026-11-11

> Final verification: 2026-11-27 (installer: 2026-11-28) — Release build 0 warnings
> / 0 errors, 237/237 tests passed, Chrome extension ZIP validation passed,
> Inno Setup 6.7.3 installer compile and static validation passed.

### Fixed
- The updater now ignores `+<commit>` build metadata in the application version,
  so v1.4.1 and later can actually detect newer releases.
- Declining an update deletes the downloaded installer and can never launch it
  when the application exits.
- A completed single-connection download no longer leaves a pending queue row
  that is downloaded again after restart.
- Concurrent downloads with the same server-provided file name now reserve
  distinct destination paths.
- The global connection limiter no longer leaks capacity or leaves workers
  waiting after a rejection.
- HTTP/2, buffer mode, and dynamic-segmentation settings now reach the engine;
  changing those settings recreates the engine for new downloads.
- Download failures now notify the UI of status/action-state changes.
- Removing an active job marks it as removed and waits for cancellation instead
  of allowing a later database write to recreate it.
- Local file/disk errors no longer trigger a full network retry; the completion
  rename is not repeated as a download attempt.
- Native messaging validates Chrome/Edge extension IDs and carries the
  `confirm` setting through to the app.
- The Chrome extension's link context menu now launches the `hyperdl://` fallback
  when native messaging is unavailable; concurrent worker startup no longer
  races context-menu creation.
- The extension privacy notice now matches the manifest and actual behavior
  (native messaging permission and local JSON handoff).
- The status bar keeps its localized "Ready" text after switching languages;
  settings import no longer applies the language twice.
- CLI/IPC startup forwards and waits before exiting, recognizes native-host
  arguments, preserves URL boundaries, and times out when the app is offline.

### Changed
- Single-connection downloads are explicitly not pausable; cancel them instead.
- Declining an update remembers the skipped release so the same download is not
  repeated on every startup; **Check for updates now** bypasses that marker.
- The installer registers a single-instance mutex and removes Chrome/Edge native
  messaging registrations on uninstall.

### Hardening (final pass, 2026-11-27)
- Pause/cancel persistence, stale-run isolation, path reservation, `Retry-After`,
  bandwidth-limit changes, and progress sampling no longer corrupt download state.
- Update checks send GitHub API headers, tolerate malformed JSON/headers, accept
  large pre-release numbers, restrict installer URLs to HTTPS GitHub releases,
  enforce idle timeouts, clean up failed installs, and avoid consent races.
- Storage layer tolerates corrupt database rows, validates window geometry,
  supports FAT16/FAT 2 GiB file limits, and redacts sensitive URLs in logs.
- Test infrastructure: runspace pool is actually attached to request handlers;
  the test project declares WPF/Windows Forms framework references.

## [1.4.0] - 2026-11-02

### Added
- Automatic updates: HyperDL downloads the newest release installer, verifies
  its SHA-256 against the release checksums, and asks before running it
  (opt-out setting).
- CLI commands over the single-instance pipe with JSON responses:
  `HyperDL.exe --list`, `--pause-all`, `--resume-all`, `--clear-completed`,
  and `--import <file>` (batch URL import).
- Dark theme with a runtime switch in Settings.
- Settings import/export (JSON) in Settings.
- Queue drag-and-drop reordering.
- Native messaging: the Chrome extension tries the app's native host first
  (no external-protocol prompt); enable it in Settings by pasting the
  extension ID from the extension's options page.

## [1.3.0] - 2026-11-01

### Added
- SHA-256 integrity: finished downloads are hashed automatically; right-click
  `Verify SHA-256…` compares against an expected value and `Copy SHA-256`
  copies the computed hash.
- Scheduled downloads: set a future start time per queued job
  (`Schedule…`); schedules persist across restarts (database schema v3).
- Per-segment progress bars and a completion summary in the details panel.
- Startup update check against GitHub Releases (opt-out; prompt-only).
- Optional HTTP/2 negotiation (`UseHttp2`, off by default).

### Changed
- The Chrome extension's `connections` parameter now overrides the per-download
  connection count, and `confirm=1` always shows the app confirmation dialog;
  `confirm=0` never bypasses the app's own confirmation setting.
- Fixed a v1.2 regression where a paused job could stay in the "Pausing" state.

## [1.2.0] - 2026-11-01

### Added
- System tray: minimize/close hides HyperDL to the tray (default on) with a
  tray menu (open, pause all, resume all, exit).
- Download notifications on completion and failure (default on).
- Opt-in clipboard URL monitoring (off by default) plus a Paste button.
- Optional shutdown prompt when the queue finishes (off by default).
- Application icon for the executable, tray, and shortcuts.

### Changed
- The global connection limiter parks waiters event-driven instead of polling.
- Removed unused localization strings; English/Traditional Chinese tables stay
  in parity (test-enforced).
- .NET analyzers enabled; build stays at zero warnings.
- Test suite grew from 115 to 154 tests (scheduler, bandwidth limiter, disk
  guard, download manager).

## [1.1.1] - 2026-10-31

### Fixed
- Three UI strings that displayed as raw keys
  (`NoCompletedMessage`, `UrlCopied`, `UrlUpdatedMessage`).
- Edit-URL dialog OK/Cancel buttons are localized.
- Recovery error messages are culture-neutral technical messages.
- The installer no longer ships debug symbols, and build paths are mapped
  out of shipped binaries (privacy).

### Added
- Version metadata in the project file; app/installer/extension aligned.
- Localization tests covering string-table parity (115 → 123 tests).

## [1.1.0] - 2026-10-27

### Added
- Concurrent segmented downloads with cooperative dynamic segmentation
  (≥ 64 MiB by default), buffer modes (`Auto`/`LowRam`/`Balanced`/`Fast`),
  retry with backoff and jitter, idle-timeout protection, `If-Range` on
  resume, disk preflight with FAT32 checks, bandwidth limiter, pending queue
  persistence with auto-resume, multi-select/context menu/search, bilingual
  UI, `hyperdl://` protocol registration, single-instance IPC, and the Chrome
  extension bridge.
