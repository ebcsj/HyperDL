# HyperDL v1.4.2 Project Cleanup Report

Date: 2026-11-28 · Scope: entire repository · Method: full-tree audit with
per-item reference verification (grep across `*.cs *.xaml *.ps1 *.iss *.js
*.csproj *.yml *.md`, excluding `bin/`, `obj/`, `.git/`), then a full rebuild
and the complete 237-test suite after removal.

## Removed — dead code (11 members in 7 files)

Every item was verified to have zero references outside its own declaration
(including XAML bindings, tests, scripts, and the installer) before removal.

| # | Location | Removed item | Reason |
|---|----------|--------------|--------|
| 1 | `Core/Downloading/DownloadSegment.cs` | `RemainingLength` property | Unused computed value; `ExpectedLength` covers the only real need. Zero references repo-wide. |
| 2 | `Core/Storage/HyperDLSettings.cs` | `UserSettingsStore.SettingsFilePath` | Redundant alias for the private `SettingsPath`; all callers use `SettingsPath`/`Load()` directly. |
| 3 | `Localization/LocalizationManager.cs` | `Get(string key)` method | All 48 call sites use static `GetString` or the `{loc:Loc}` markup extension; `Get` was a dead duplicate of the indexer. |
| 4 | `Localization/LocalizationManager.cs` | `LanguageChanged` event (+ its raise in `Apply`) | Declared and raised but never subscribed anywhere in `.cs`/`.xaml`. The live localization update path is the `Item[]` PropertyChanged notification consumed by `LocExtension`. |
| 5 | `Localization/LocalizationManager.cs` | `CurrentLanguage` property (+ its write and PropertyChanged raise) | Written only inside `Apply`; never read externally — the UI tracks the active language via settings. Removing it also removed a redundant notification. |
| 6 | `Core/Downloading/DownloadJob.cs` | `IsResumable` property (+ `Raise` call) | Re-derived everywhere from `Session`/`CanResume`; no XAML binding, no reader. |
| 7 | `Core/Downloading/DownloadJob.cs` | `IsActive` property (+ `Raise` call) | Declared and notified but never read or bound anywhere. |
| 8 | `Core/Downloading/DownloadEngine.cs` | `BufferMode` property | Zero readers — all `BufferMode` references resolve to options/session/engine internals, never the engine's exposed property. |
| 9 | `Core/Downloading/DownloadEngine.cs` | `SpeedLimitKBps` property | Zero readers — all references target `HyperDLSettings.SpeedLimitKBps` or `DownloadEngineOptions.SpeedLimitKBps`. |
| 10 | `Core/Downloading/ConcurrencyGate.cs` + `Core/Networking/GlobalConnectionLimiter.cs` | `Limit` properties (dead pair) | The only read of `ConcurrencyGate.Limit` was by `GlobalConnectionLimiter.Limit`, which itself had zero readers (including tests). |
| 11 | `Core/Downloading/ConcurrencyGate.cs` | `Waiter.CancellationToken` property | Constructor parameter was captured into a property nobody read; the cancellation registration uses the outer parameter directly. Constructor parameter removed with it. |

## Fixed — redundant-resource issue resolved without deletion

- **`THIRD_PARTY_NOTICES.zh-TW.md` was missing from shipped binaries.** The
  English notices link to it by relative path, but neither
  `scripts/publish.ps1` nor `.github/workflows/build.yml` copied it into the
  publish output, so the installed copy contained a dead link. **Fix:** both
  copy steps now ship the zh-TW file. (Deleting the zh-TW notices was
  rejected: it is an active link target and part of the bilingual doc
  convention.)

## Verified clean — explicitly kept

| Area | Result |
|------|--------|
| `Assets/` | Single `app.ico`, referenced by `HyperDL.csproj` `ApplicationIcon`. |
| `Themes/` | `Dark.xaml` + `Light.xaml`, both loaded dynamically by `App.xaml.cs` `ApplyTheme`. |
| Localization | 187 resource keys defined, 0 unused. |
| `docs/` (26 other files) | Every file has inbound links from READMEs, docs, or `.github`. |
| `docs/images/README*.md` | Kept: documented placeholder for planned screenshots, listed by `docs/PROJECT_STRUCTURE.md`; not orphaned, not duplicated, folder not empty. |
| `scripts/` (7 files) | All referenced by workflows, release checklist, or READMEs (`benchmark/test-server/test-installer` are manual dev tools, intentionally workflow-independent). |
| `.github/` | All workflow references point at existing files; no unused workflows. |
| `installer/` | `HyperDL.iss` consumed by build/test scripts; READMEs linked from docs. |
| `extension/` (12 files) | All 12 in `build-extension.ps1` requiredFiles or manifest references; icon PNG hashes distinct — no duplicates. |
| Root sources | `SegmentPercentConverter.cs` (XAML binding), `TextPromptWindow.cs`, `HyperDL.sln` (correct project refs) all alive. |
| Dependency | `Microsoft.Data.Sqlite` 8.0.11 actively used by `DownloadDatabase` — kept. |
| csproj `<Using Remove>` | Premise still holds (tray code fully-qualifies WinForms/Drawing). |
| Empty folders | None outside `bin/obj/.git`. |
| Duplicate files | md5 across all tracked files: zero identical pairs. |
| Temp/scratch files | None (`*.tmp`, `*.bak`, `*.orig`, TODO/FIXME markers: none). |
| Git index | `RELEASE_NOTES_v1.2.0/1.3.0/1.4.0.md` deletions already made in the working tree (pre-existing, left unstaged as found). |

## Verification after cleanup

- Release-quality Debug build: 0 warnings, 0 errors.
- Test suite: **237/237 passed** (5 m 34 s).
- End-to-end: app launches, main window opens and responds; CLI `--list` and
  `--pause-all` work against a running instance.
- Chrome extension ZIP rebuilt (manifest + README at 1.4.2) and revalidated:
  12 entries, permissions/CSP/HTML/JS checks passed.
- Version consistency (`verify-release.ps1 -Tag v1.4.2`): passed.
