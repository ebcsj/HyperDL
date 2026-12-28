# HyperDL v1.5.0 Release Notes

## HyperDL v1.5.0

A major UI overhaul and Chrome integration release for the Windows x64 download
manager and its Manifest V3 browser bridge.

### Highlights

- **Full Light / Dark / System theme overhaul**:
  - Expanded `Themes/Light.xaml` and `Themes/Dark.xaml` to 41 aligned brush tokens
    and moved shared control styles and templates into `Themes/Controls.xaml`
    (`ComboBox`, `CheckBox`, `ContextMenu`, `ScrollBar`, `DataGrid`, `ToolTip`,
    `Separator`, and indeterminate `ProgressBar`).
  - Added `ThemeManager` with three-state theme selection (`System`, `Light`,
    `Dark`), live Windows `AppsUseLightTheme` change listening, and a header
    quick-toggle button while preserving migration from legacy `DarkMode`.
  - Replaced `MessageBox.Show` dialogs across the main shell with
    `ThemedDialog`, added Segoe MDL2 glyphs across toolbar buttons and context
    menus, rounded status chips with warning indicators on failed/recoverable
    rows, search watermark + clear button, Windows taskbar progress
    (`TaskbarItemInfo`), and grouped sections with fade-in animation in the
    settings overlay.
- **Chrome extension UI refresh & i18n**:
  - Added `_locales/en/messages.json` and `_locales/zh_TW/messages.json` plus
    `i18n.js` with manual language override (`auto` / `en` / `zh-TW`), live
    native-host connection testing (`{type: "ping"}`), editable popup URL input,
    and local recent-sends history (`chrome.storage.local`).
- **Chrome auto-takeover browser downloads (opt-in)**:
  - Added `downloads` and `notifications` permissions, `autoTakeover` (default
    `false`) and `notifyOnTakeover` (default `true`) settings, a quick toggle in
    the popup, and `chrome.downloads.onCreated` interception over native
    messaging only (never falling back to `hyperdl://`, and automatically
    resuming Chrome's download if HyperDL is unavailable).
  - Extended native-messaging (`filename`) and `hyperdl://add` (`name`)
    contracts through `App.xaml.cs`, `ActivationParser`, `MainWindow.xaml.cs`,
    and `DownloadManager.AddUrl` so Chrome's suggested filename is preserved
    after HTTP probing.

### Known Limitations

- Auto-takeover does not forward browser cookies or `Referer` headers
  (`UseCookies = false` in `DownloadEngine`); login-gated or anti-hotlink links
  may fail in HyperDL and must be retried in Chrome.

### Verification

- Version consistency (`scripts/verify-release.ps1 -Tag v1.5.0`): passed
  (csproj `1.5.0` = installer `1.5.0.0` = extension manifest `1.5.0`).
- Release build (`HyperDL.sln`): 0 warnings / 0 errors.
- Test suite (`HyperDL.Tests`): 253/253 passed.
- Chrome extension ZIP validation (`scripts/build-extension.ps1`): passed
  (15 entries, manifest version `1.5.0`, permissions, CSP, HTML, and JS checks
  passed).
- Inno Setup installer (`installer/HyperDL.iss`, Inno Setup 6.7.3) and
  `scripts/test-installer.ps1` static validation: PASS.

### Release Assets

| File | Size (bytes) | SHA-256 |
|------|-------------:|---------|
| `HyperDL_1.5.0_Setup.exe` | 52,292,985 | `16eb94f79b63f76e17e3d34669962537c073c0d0e073b1f66780ea4d2fb37115` |
| `HyperDL-Chrome.zip` | 34,284 | `624ff878130db5320f2864ccf386fc6b40dd80cc58e1739bb0ca908981d506f2` |

Both files and `SHA256SUMS.txt` are staged in `artifacts/release/`.
