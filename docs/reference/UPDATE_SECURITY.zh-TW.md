# 更新安全與行為

HyperDL 會向專案的 GitHub Releases API 查詢最新穩定版本。此檢查為 best effort，
可在設定關閉「啟動時檢查更新」；設定頁也提供「立即檢查更新」。

## 流程

1. 讀取 `https://api.github.com/repos/ebcsj/HyperDL/releases/latest`。
2. 忽略 draft，要求 HTTPS GitHub release URL、installer asset 與
   `SHA256SUMS.txt`。
3. 將 installer 下載到獨立暫存資料夾。
4. 解析 installer 檔名對應的 SHA-256，並在本機重新計算。
5. 不相符時刪除 installer 並停止。
6. 安裝前詢問使用者；預設開啟自動下載，但一定要明確按 **是** 才會安裝。
7. 執行 installer 前再次計算 SHA-256。
8. 按 **否** 時刪除 installer 並記住略過版本；關閉程式絕不會執行已拒絕的
   installer。

## 信任模型與殘餘風險

- 傳輸使用平台 TLS 憑證驗證預設值。
- checksum 檔案來自同一個 GitHub release。它能偵測損壞與意外不一致，但無法
  防止 GitHub 儲存庫／release 被入侵；它不等於獨立簽章 manifest。
- installer 沒有 Authenticode 簽章，Windows SmartScreen 可能警告。
- 未來若要加入簽章 manifest 或 Authenticode，需要受保護的簽章金鑰與獨立於
  此儲存庫的發布流程。
- v1.4.0 的版本解析器拒絕 SDK 附加的 `+<commit>` metadata，因此更新器無法
  偵測新版本；v1.4.1 已修正，v1.4.0 使用者必須手動安裝一次。

## 非目標

- 靜默安裝。
- 降級。
- 官方 GitHub 儲存庫以外的更新來源。
- 未驗證 checksum 或未經明確確認就執行更新。
