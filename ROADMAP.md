# HyperDL 改進路線圖

> 更新日期：2026-12-04
> 目前版本：v1.5.0
> 本檔案是版本狀態與後續工作的單一來源；未列入承諾範圍的項目不保證發布。

## 已完成

### v1.1–v1.3
- 分段下載、動態分段、緩衝區模式、重試／逾時、磁碟預檢。
- 暫停／續傳、SQLite 恢復、佇列持久化、單一實例 IPC。
- 系統匣、通知、剪貼簿監看、完成後關機確認。
- SHA-256、排程下載、HTTP/2 選項、分段進度、更新檢查。
- 英文／繁體中文介面、安裝器、Chrome 擴充功能。

### v1.4.0
- 自動更新、CLI JSON 指令、原生訊息（native messaging）。
- 深色主題、設定匯入／匯出、佇列拖曳排序。
- GitHub Release 與 `SHA256SUMS.txt` 發布流程。

### v1.4.1
- 修正 v1.4.0 更新器無法解析 `1.4.0+<commit>` 的問題。
- 修正使用者選「不要更新」後，關閉程式仍執行安裝檔。
- 拒絕更新時刪除安裝檔並記錄略過版本；支援「立即檢查更新」。
- 修正單連線下載完成後，重啟又重複下載。
- 同檔名並行下載使用獨立路徑保留。
- 全域連線限制器改為 event-driven，修正 permit 洩漏。
- HTTP/2、BufferMode、DynamicSegmentation 正確傳入引擎。
- 修正失敗狀態 UI、排程提示、SHA-256 驗證輸入、設定匯出訊息、欄位寬度保存、系統匣語言。
- 原生訊息驗證 extension ID、傳遞 confirm；解除安裝清除 native host。
- 新增 v1.4.1 回歸測試與版本一致性檢查。
- 最終強化（2026-11-27）：Chrome 擴充功能右鍵選單回退與並行啟動、隱私權宣告同步、
  暫停／取消持久化與舊 run 隔離、`Retry-After`／頻寬限制修正、狀態列語言切換、
  CLI/IPC 啟動轉送、更新 API 標頭與同意競態、資料庫壞資料容錯、敏感 URL 遮罩。
- 最終驗證：Release build 0 警告／0 錯誤、237/237 測試通過、extension ZIP 驗證通過、
  Inno Setup 6.7.3 安裝檔編譯與靜態檢查通過（2026-11-28）。

### v1.4.2
- 修正一般啟動誤入 CLI 分支導致程式完全無法開啟的問題；CLI 模式改以指令文字判定。
- 修正更新流程失敗摧毀較新更新的 Ready 狀態；拒絕／取消更新與安裝檔啟動改於同一鎖下執行。
- IPC `urls` 內含非字串元素時略過無效項目，不再整體拒絕。
- 修正工作列表進度條對唯讀 `Percentage` 的 TwoWay 繫結當機（`RangeBase.Value` 預設 TwoWay）。
- GitHub Release 下載限定安裝檔與 Chrome 擴充功能 ZIP。

### v1.4.3
- 修正選取下載時「TwoWay 或 OneWayToSource 繫結無法在唯讀屬性 'ActiveConnections'
  上運作」的未預期錯誤對話框：詳情面板以 `Run` 呈現連線數／分段／緩衝值，
  `Run.Text` 自 .NET 4 起預設 TwoWay，三個繫結皆改為明確單向
  （與 v1.4.2 進度條修正同類；工作列表欄位已受 `IsReadOnly="True"` 保護）。
- 移除零引用死碼：`SegmentScheduler.IncompleteCount`、`ProtocolRegistration.IsRegistered()`。
- 清理過期本機建置殘留與舊版 Release Notes；詳見 `CLEANUP_REPORT_v1.4.3.md`。

### v1.5.0（本版）
- 桌面端 UI 全面改版與完整主題系統（41 個亮／暗主題畫刷、`Themes/Controls.xaml`、三態主題切換、工作列進度、`ThemedDialog`、工具列與右鍵選單圖示）。
- Chrome 擴充功能 UI 翻新（EN / zh-TW 手動語系切換、原生訊息連線測試與狀態燈、可編輯網址、最近傳送記錄）。
- Chrome 擴充功能新增「自動接管瀏覽器下載」（預設關閉，僅走原生訊息並在失敗時自動 `resume`）與建議檔名合約傳遞（已知限制：目前不轉傳 Cookie/Referer）。

## 後續候選（未承諾）

- 資料庫 schema v4：單連線完成歷史、SHA-256、錯誤、佇列順序、使用者暫停狀態。
- 真正的佇列排程器：拖曳排序影響下一個開始的工作，且順序持久化。
- Hash 不佔用下載並行 slot；checkpoint 批次化。
- 下載引擎 Cookie / Referer 標頭支援。
- .NET 10 LTS 升級（目前 .NET 8 已到支援終止點）。
- MainWindow 服務化／MVVM 漸進重構。
- CLI `--version`、`--help`、穩定 JSON schema 與錯誤 exit code。

## 不在目前範圍

- FTP/FTPS、BitTorrent、magnet。
- DRM 繞過、受保護串流擷取、TLS 憑證驗證關閉。
- 任意命令執行、下載後自動執行檔案。
- Authenticode 簽章（沒有憑證；文件必須如實說明 checksum 的限制）。
- 雲端同步、多來源鏡像、跨平台 UI。

## 原則

1. 先確保更新同意、檔案完整性與資料不遺失，再談速度。
2. 任何資料庫遷移先備份，並以 transaction 執行。
3. 網路錯誤與本機檔案錯誤分開處理，不因磁碟或 rename 失敗重抓整個檔案。
4. 全域緩衝與連線上限不得因設定變更而失效。
5. 預設安全：外部下載確認、native host 只允許有效 extension ID、更新未確認不執行。
6. 每個版本：Release build 0 warnings、全部測試通過、英文／繁中文件同步。
