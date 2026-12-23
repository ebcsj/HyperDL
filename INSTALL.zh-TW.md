# HyperDL 安裝指南

本指南說明如何下載與安裝 HyperDL Windows x64 安裝程式。

## 下載

1. 從官方 GitHub Release 的附件中下載 `HyperDL_1.4.3_Setup.exe`。
2. 請務必只從官方 GitHub Release 頁面下載。
3. 如需瀏覽器整合，可從同一個 Release 下載 `HyperDL-Chrome.zip`（參見 `CHROME_EXTENSION.zh-TW.md`）。

## 安裝

1. 執行 `HyperDL_1.4.3_Setup.exe`。
2. 依照安裝程式畫面指示操作。
3. 預設會以目前使用者安裝至 `%LocalAppData%\Programs\HyperDL`。
4. 安裝過程中可選擇建立桌面捷徑。

## 更新既有安裝

1. 從 GitHub Release 下載最新的版本化 Setup，例如 `HyperDL_1.4.3_Setup.exe`。
2. 執行安裝程式即可更新既有的 HyperDL 安裝。
3. 安裝完成後即可啟動 HyperDL。

## 注意事項

- 僅支援 Windows x64。
- 安裝程式尚未簽署，首次執行時 Windows SmartScreen 可能會顯示警告。
- 每個 Release 附有 `SHA256SUMS.txt`，收錄安裝程式與 Chrome 擴充 ZIP 的檢查碼；執行安裝程式前建議先比對。
- HyperDL 採用每個使用者安裝，預設不需要系統管理員權限。
