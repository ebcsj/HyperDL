# HyperDL v1.4.2 Release Notes

## HyperDL v1.4.2

This is a critical fix release for the Windows x64 download manager. It repairs
a startup bug introduced in the v1.4.1 CLI/IPC work that prevented the
application from opening at all, and republishes everything at version 1.4.2.

### Fixed

- **The app could not open.** A plain launch (double-click, protocol
  activation, "Download with HyperDL" from the browser) took the
  CLI-command branch: the gate checked `cli.Command is not null`, but
  `ParseCliCommand` always returns an empty (never null) command for a normal
  GUI launch. Every cold start therefore printed
  `{"ok":false,"error":"HyperDL is not running."}` and shut down without ever
  showing the window. CLI mode is now detected by the command text.
- All CLI commands keep their v1.4.1 behavior: `--list`, `--pause-all`,
  `--resume-all`, `--clear-completed`, and `--import <file>` talk to the
  running instance over the named pipe; `--import` still falls back to a
  normal cold-start activation when HyperDL is offline.
- An update-flow failure no longer destroys a newer update's pending Ready
  state, and a declined/cancelled update can no longer be launched: the
  consent re-check and the installer launch now run under the same lock.
- Rendering the job list no longer throws "TwoWay or OneWayToSource binding
  cannot work on the read-only property 'Percentage'". `ProgressBar.Value` is
  TwoWay by default in WPF, so both progress bars (job list and segment bars)
  are now explicitly one-way against the read-only source properties. The
  error dialog on startup is gone and progress bars render correctly.

### Changed

- Release downloads are reduced to the installer (`HyperDL_<version>_Setup.exe`)
  and the Chrome extension ZIP (`HyperDL-Chrome.zip`). The portable ZIP is no
  longer produced, and `SHA256SUMS.txt` covers the two shipped files.

### Verification

- Release build: 0 warnings / 0 errors.
- Tests: 237/237 passed.
- Chrome extension ZIP validation passed (manifest version 1.4.2; permissions,
  CSP, HTML references, and JavaScript restrictions unchanged).
- Inno Setup installer compile and static validation passed (AppVersion
  1.4.2.0).
- End-to-end check: the app launches, the main window opens and responds;
  `--list` and `--pause-all` respond correctly against a running instance, and
  a second launch still activates the existing window instead of spawning a
  second process.
