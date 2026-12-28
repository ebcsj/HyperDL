# HyperDL v1.5.0 Project Cleanup Report

Date: 2026-12-04 · Scope: entire repository · Method: full-tree audit with
per-item reference verification (grep across `*.cs *.xaml *.ps1 *.iss *.js
*.json *.yml *.csproj *.md`, MD5 duplicate hashing across non-build files,
empty-directory scan, localization/theme/style key parity and usage checks;
excluding `bin/`, `obj/`, `.git/`, `artifacts/`), followed by a full Release
rebuild, full test suite, extension packaging validation, and installer
compilation/static validation after removal.

## Removed — dead code & redundant overloads

Every item was verified to have zero references outside its own declaration
before removal.

| # | Location | Removed item | Reason |
|---|----------|--------------|--------|
| 1 | `App.xaml.cs` | `ApplyTheme(bool dark)` method | Legacy static wrapper delegating to `ThemeManager.ApplyDark(dark)`; zero callers anywhere in C# or XAML after `ThemeManager` was introduced (two comments in `App.xaml` and `Themes/Controls.xaml` were updated to reference `ThemeManager.Apply`). |
| 2 | `ThemedDialog.cs` | 3-arg and 4-arg `Show(...)` convenience overloads | All 9 callers in `App.xaml.cs` and `MainWindow.xaml.cs` called the 5-arg overload. Replaced with default parameter values on the single `Show(...)` method, eliminating dead overloads without breaking compatibility. |
| 3 | `extension/_locales/en/messages.json` & `extension/_locales/zh_TW/messages.json` | `errorNotSendable` i18n key | Defined in both locale files, but zero references exist in `extension/*.html`, `extension/*.js`, or `extension/manifest.json` (`popup.js` uses `errorNotHttp` and `errorUrlUnavailable` instead). |
| 4 | `extension/i18n.js` | `I18N_LANGUAGES` constant | Declared `["en", "zh-TW"]` with zero references anywhere in `extension/` or build scripts. |
| 5 | `extension/styles.css` | `.field > .field-label` CSS selector | Unused selector left over from before `popup.html` switched from a static `<div class="field-label">` to `<label for="tab-url">`. |

## Removed — unused / superseded files & stale build residue

| # | Path | Kind | Reason |
|---|------|------|--------|
| 6 | `.zcode/plans/plan-sess_34e16a99-a902-411a-a3df-640c0e2f9e01.md` and `.zcode/` | Untracked tool directory | Left behind by an earlier planning session; zero references anywhere in the repo. Removed file and empty directories. |
| 7 | `RELEASE_NOTES_v1.4.2.md` | Tracked file | Superseded release notes with zero code/script/workflow references, following the project's rolling-window precedent (`RELEASE_NOTES_v1.4.1.md` was removed in v1.4.3). Full v1.4.2 history remains in `CHANGELOG.md`; `docs/PROJECT_STRUCTURE.md` and `docs/PROJECT_STRUCTURE.zh-TW.md` were updated to list `RELEASE_NOTES_v1.4.3.md` and `RELEASE_NOTES_v1.5.0.md`. |
| 8 | `CLEANUP_REPORT_v1.4.2.md` | Tracked file | Superseded v1.4.2 cleanup report with zero inbound references anywhere in the repository (`CLEANUP_REPORT_v1.4.3.md` remains referenced by `CHANGELOG.md` and `ROADMAP.md`). |
| 9 | `artifacts/release/HyperDL_1.4.3_Setup.exe` | Untracked, Git-ignored local file | Stale v1.4.3 installer left in `artifacts/release/`; deleted so `artifacts/release/` contains only v1.5.0 assets and `SHA256SUMS.txt`. |
| 10 | `installer/Output/HyperDL_Setup.exe` (old build) | Untracked, Git-ignored local file | Old v1.4.3 installer left in `installer/Output/`; deleted prior to compiling the fresh v1.5.0 installer. |

## Fixed — stale references & validation compatibility

- `extension/i18n.js`: `loadMessages` called `fetch(url)` via a local variable,
  which triggered `scripts/build-extension.ps1`'s strict `fetch(chrome.runtime.getURL(...))`
  security pattern check; updated to inline `fetch(chrome.runtime.getURL(...))`.
- `scripts/build-extension.ps1`: added `"downloads"` and `"notifications"` to
  `$allowedPermissions` to match the updated `extension/manifest.json`.
- `docs/PROJECT_STRUCTURE.md` & `docs/PROJECT_STRUCTURE.zh-TW.md`: added
  `Themes/Controls.xaml`, `ThemeManager.cs`, `ThemedDialog.cs`, added the
  previously missing `HyperDL.Tests/Platform/` row, updated the `extension/`
  description (`_locales/`, `i18n.js`), and updated current release notes and
  cleanup report links.
- `installer/README.md` & `installer/README.zh-TW.md`: corrected the stale
  claim that no `[UninstallDelete]` section exists (documenting the actual
  `com.ebcsj.hyperdl.json` and Chrome/Edge registry cleanup).
- `SECURITY.md` & `SECURITY.zh-TW.md`: updated current supported version to
  `v1.5.0`.
- `docs/ARCHITECTURE.md` & `docs/ARCHITECTURE.zh-TW.md`: updated shell
  integration for three-state theming (`ThemeManager`, `Controls.xaml`,
  `ThemedDialog`), taskbar progress, drag-and-drop URLs, and Chrome v1.5.0
  auto-takeover with preserved `filename`/`name`.
- `docs/reference/THREAT_MODEL.md` & `docs/reference/THREAT_MODEL.zh-TW.md`:
  documented the trust boundary for opt-in Chrome auto-takeover.
- `docs/user-guides/USER_GUIDE.en.md`, `docs/user-guides/USER_GUIDE.md`,
  `docs/user-guides/TROUBLESHOOTING.en.md`, and
  `docs/user-guides/TROUBLESHOOTING.md`: updated theme/extension usage,
  preserved filenames, and auto-takeover troubleshooting (including the
  Cookie/`Referer` limitation).
- `README.md`, `README.zh-TW.md`, `INSTALL.md`, `INSTALL.zh-TW.md`,
  `CHROME_EXTENSION.md`, `CHROME_EXTENSION.zh-TW.md`, `extension/README.md`,
  `extension/PRIVACY.md`, `CHANGELOG.md`, `ROADMAP.md`, `scripts/README.md`,
  and `.github/RELEASE_CHECKLIST.md`: synchronized to v1.5.0, updated recorded
  test counts (`253/253`), and documented the UI overhaul and opt-in Chrome
  auto-takeover feature.

## Audited and kept — verified alive

| Area | Result |
|------|--------|
| C# types & converters | All public/internal types in `Core/`, `Platform/`, `Localization/`, and root (`ThemeManager`, `ThemedDialog`, `TextPromptWindow`, `SegmentPercentConverter`, `NullToCollapsedConverter`, `NullToBoolConverter`) are actively referenced. `ConvertBack` methods are kept as required by `IValueConverter`/`IMultiValueConverter`. |
| `HyperDLSettings.DarkMode` | Kept intentionally for migrating pre-v1.5.0 `settings.json` files (`UserSettingsStore.LoadFrom`). |
| Theme tokens (`Themes/Light.xaml` & `Themes/Dark.xaml`) | 41 keys each, identical key sets, zero unused brushes across `*.xaml` and `*.cs`. |
| Shared styles (`Themes/Controls.xaml`) | Every named style and converter key is referenced in XAML or code-behind. |
| App localization (`Localization/LocalizationManager.cs`) | English and Traditional Chinese tables have identical key sets and zero unused keys (verified by audit and `LocalizationManagerTests`). |
| Extension locales (`extension/_locales/*/messages.json`) | Identical key sets across `en` and `zh_TW`, zero unused keys after removing `errorNotSendable`. |
| Duplicate files (MD5) | Zero duplicate files across the repository (excluding `bin/`, `obj/`, `.git/`, `artifacts/`). |
| Empty folders | Zero empty directories outside `.git/` and build folders after removing `.zcode/`. |
| Dependencies | `Microsoft.Data.Sqlite` `8.0.11` (app) and `Microsoft.NET.Test.Sdk` `17.8.0` / `xunit` `2.5.3` / `xunit.runner.visualstudio` `2.5.3` (tests) are all actively used. |
| Roslyn code-style/dead-code scan | Built `HyperDL.csproj` with `EnforceCodeStyleInBuild=true` and `AnalysisLevel=latest-recommended`: zero dead-type, unused-field, unused-method, or unused-parameter warnings (`CA1812`, `CA1823`, `CA1801`, `IDE0051`, `IDE0052`, `CS0169`, `CS0414`, `CS0649`). |
| Extension CSS & JS audit | All remaining CSS classes in `extension/styles.css` and functions/constants in `extension/*.js` are actively referenced. |
| Markdown link integrity | Checked every relative markdown link across all `.md` files in the repository: zero broken links. |
| `docs/images/` | Kept as documented screenshot placeholder per `docs/images/README.md`. |

## Verification after cleanup

- Version consistency (`scripts/verify-release.ps1 -Tag v1.5.0`): **passed**
  (`HyperDL.csproj` `1.5.0` = `installer/HyperDL.iss` `1.5.0.0` = `extension/manifest.json` `1.5.0`).
- Release build (`HyperDL.sln -c Release`): **0 warnings / 0 errors**.
- Test suite (`HyperDL.Tests`): **253/253 passed** (including new tests for
  `ActivationParser` `name` parameter, `DownloadManager` `suggestedFileName`
  preservation after HTTP probe, and `ThemeManager.IsDark`).
- Chrome extension ZIP (`scripts/build-extension.ps1`): **passed**
  (`artifacts/extension/HyperDL-Chrome.zip`, 34,284 bytes, 15 entries, manifest
  version `1.5.0`, SHA-256 `624ff878130db5320f2864ccf386fc6b40dd80cc58e1739bb0ca908981d506f2`).
- Installer (`installer/HyperDL.iss` via Inno Setup 6.7.3 + `scripts/test-installer.ps1`):
  **PASS** (`installer/Output/HyperDL_Setup.exe`, 52,292,985 bytes, SHA-256
  `16eb94f79b63f76e17e3d34669962537c073c0d0e073b1f66780ea4d2fb37115`).
- Release assets staged in `artifacts/release/`: `HyperDL_1.5.0_Setup.exe`,
  `HyperDL-Chrome.zip`, and `SHA256SUMS.txt`.
