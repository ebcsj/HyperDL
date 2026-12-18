# HyperDL v1.4.1 Release Notes

## HyperDL v1.4.1

This is a correctness update for the Windows x64 download manager. It repairs
the v1.4.0 update check and install-consent flow, fixes a single-connection
download that reappeared after restart, and hardens several reliability and
security paths.

### Important upgrade note

The v1.4.0 updater could not detect newer releases. The .NET SDK appends
`+<commit>` to `AssemblyInformationalVersion`, and the v1.4.0 version parser
rejected that suffix. Users on v1.4.0 must install v1.4.1 manually once. From
v1.4.1 onward, automatic update checks work again.

### Fixed

- Automatic updates now compare versions containing build metadata such as
  `1.4.0+017da1f...`, so a newer release is detected.
- Declining an update deletes the downloaded installer. Closing HyperDL later
  can never launch that declined installer.
- The downloaded installer is checksum-verified again immediately before it is
  launched. A mismatch or missing file stops installation.
- Rejected updates remember the skipped release, so the same download is not
  attempted on every startup. **Check for updates now** overrides that marker.
- A completed single-connection download no longer leaves a pending queue row
  that would be downloaded again after a restart.
- Concurrent downloads with the same server-provided file name reserve distinct
  destination paths.
- The global connection limiter no longer leaks capacity or strands waiting
  workers.
- HTTP/2, buffer mode, and dynamic segmentation settings now reach the download
  engine; changes apply to new downloads.
- Failed jobs now notify the UI of status and action-button state changes.
- Removing an active job marks it as removed and waits for cancellation, so a
  late database write cannot recreate it.
- Local disk/file errors no longer trigger a full network retry. The final
  rename is not treated as a reason to download the file again.
- Single-connection downloads are explicitly not pausable; cancel them instead.
- Chrome/Edge native messaging validates the extension ID and carries the
  `confirm` setting through to the app.

### Security / installer

- Update asset URLs must be HTTPS GitHub release URLs; downloaded file names
  are sanitized before writing.
- The installer now uses a single-instance mutex and removes Chrome/Edge native
  messaging registrations on uninstall. User settings, history, and downloads
  are still kept.
- SHA-256 release checksums are verified, but the installer is not
  Authenticode-signed. A compromised GitHub release could replace both the
  installer and its checksum. Download only from the official release page.

### Download and install

1. Download `HyperDL_1.4.1_Setup.exe` from the GitHub Releases page.
2. Run the installer. Existing settings and download history are preserved.
3. v1.4.0 users must perform this update manually because the old updater is
   the component being fixed.

### Verification

Release build: **0 warnings, 0 errors**. Test run: **237 passed, 0 failed**
(2026-11-11). Native-host ping smoke test returned `ok: true` with version
`1.4.1+<commit>`. The portable ZIP contains no PDB files, and the extension ZIP
contains 12 validated entries. Run the local checks:

```powershell
& "C:\Program Files\dotnet\dotnet.exe" build HyperDL.sln -c Release
& "C:\Program Files\dotnet\dotnet.exe" test HyperDL.sln -c Release --no-build
```

### Limitations

- Windows x64 and direct HTTP/HTTPS file URLs only.
- FTP/FTPS, BitTorrent, and a full multi-job scheduler are not supported.
- Pause/resume is available only for segmented downloads with a known size and
  confirmed range support.
- Completed single-connection downloads are not kept in persistent history after
  restart; this is planned for the v1.5 history schema.
- The installer is unsigned.

---

## 繁體中文版

HyperDL v1.4.1 是 Windows x64 下載管理器的正確性更新，修正 v1.4.0 的更新檢查與
安裝同意流程、單連線下載重啟後重複出現的問題，並強化多項可靠性與安全路徑。

### 重要升級說明

v1.4.0 的更新器無法偵測新版本。.NET SDK 會在 `AssemblyInformationalVersion`
附加 `+<commit>`，而 v1.4.0 的版本解析器會拒絕此後綴。v1.4.0 使用者必須手動
安裝 v1.4.1 一次；從 v1.4.1 起，自動更新檢查才會恢復正常。

### 修正內容

- 自動更新可正確比較含 `1.4.0+017da1f...` build metadata 的版本。
- 使用者選「不要更新」時刪除已下載安裝檔；之後關閉程式絕不會執行它。
- 啟動安裝程式前再次驗證 SHA-256；檔案遺失或不相符即停止。
- 記住已略過的版本，避免每次啟動重複下載；「立即檢查更新」可略過此標記。
- 單連線下載完成後不再留下 pending 佇列資料，重啟不會重複下載。
- 同檔名並行下載會保留不同目的地路徑。
- 全域連線限制器不再洩漏容量或讓 worker 卡住。
- HTTP/2、BufferMode、動態分段設定會正確套用到新下載。
- 失敗工作會正確更新 UI 狀態與可用按鈕。
- 移除進行中工作時會標記 tombstone 並等待取消，避免稍後又被寫回資料庫。
- 本機磁碟／檔案錯誤不再觸發整個網路重試；最終 rename 失敗不會重抓檔案。
- 單連線下載明確標示為不可暫停，請使用取消。
- Chrome/Edge 原生訊息會驗證 extension ID，並傳遞 confirm 設定。

### 安全與安裝器

- 更新 asset 僅接受 HTTPS GitHub Release URL；下載檔名會先清理。
- 安裝器加入單一實例 mutex，解除安裝時清除 Chrome/Edge native messaging
  註冊；設定、歷史與下載檔案仍保留。
- 更新使用 release SHA-256 checksum 驗證，但安裝程式沒有 Authenticode
  簽章；若 GitHub Release 遭入侵，安裝檔與 checksum 可能同時被替換。
  請只從官方 Release 頁面下載。

### 下載與安裝

1. 從 GitHub Releases 下載 `HyperDL_1.4.1_Setup.exe`。
2. 執行安裝程式；既有設定與下載歷史會保留。
3. v1.4.0 使用者必須手動更新，因為損壞的正是舊版更新器。

### 驗證

Release build：**0 警告、0 錯誤**。測試：**237 項通過、0 失敗**（2026-11-11）。
Native host ping smoke test 回傳 `ok: true` 與版本 `1.4.1+<commit>`；portable ZIP
不含 PDB，extension ZIP 的 12 個項目均通過驗證。

### 限制

- 僅支援 Windows x64 及直接 HTTP/HTTPS 檔案網址。
- 不支援 FTP/FTPS、BitTorrent、完整多工作排程器。
- 暫停／續傳僅適用於已知大小且確認支援 Range 的分段下載。
- 已完成的單連線下載在重新啟動後不會保留於持久歷史；此項列入 v1.5 歷史資料庫工作。
- 安裝程式未簽章。
