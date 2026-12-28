# HyperDL Chrome 擴充功能

本指南說明如何下載並載入 HyperDL Chrome 擴充功能，讓瀏覽器把下載連結交給
HyperDL 桌面應用程式。

擴充功能版本：**1.5.0**。

## 下載

1. 從官方 GitHub Release 下載 `HyperDL-Chrome.zip`，或使用原始碼產生的
   `artifacts/extension/HyperDL-Chrome.zip`。
2. 將 ZIP 解壓縮到本機資料夾（載入後請保留此資料夾）。

## 在 Chrome 載入（開發人員模式）

1. 開啟 Chrome，前往 `chrome://extensions/`。
2. 開啟右上角「開發人員模式」。
3. 點選「載入未封裝項目」。
4. 選擇包含 `manifest.json` 的解壓縮資料夾。
5. HyperDL 擴充功能會出現在擴充功能清單中。

## 使用方式

1. 確認 HyperDL 已安裝並執行中。
2. 點選 HyperDL 擴充功能圖示，可檢視／編輯網址、檢查桌面端連線狀態、查看最近傳送記錄，並將支援的下載連結送到 HyperDL。
3. 若已設定原生訊息，擴充功能會透過本機 native host 直接傳送；否則退回
   `hyperdl://` 協定，Windows 可能會顯示確認視窗。
4. 若 HyperDL 要求確認，請在應用程式內確認下載。

## 自動接管瀏覽器下載（預設關閉）

開啟後，擴充功能會在 Chrome 開始下載 HTTP/HTTPS 連結時自動攔截，改由 HyperDL 接手下載。

### 開啟方法

1. 先完成下方**原生訊息設定**，並確認連線測試成功。
2. 開啟擴充功能的**設定**頁（或在彈出視窗勾選**自動接管 Chrome 下載**快速開關），啟用**自動接管瀏覽器下載**。

### 運作方式

1. 當你在 Chrome 點擊下載連結（`chrome.downloads.onCreated`）且已啟用自動接管、網址為 `http://` 或 `https://`（排除 `blob:`、`data:`）時，擴充功能會立即暫停 Chrome 的下載。
2. 透過原生訊息 `com.ebcsj.hyperdl` 送出 `{type: "add", url, connections, confirm, filename}`；自動接管只走原生訊息，不會退回 `hyperdl://`（避免每次下載彈出 OS 確認視窗與新分頁）。
3. HyperDL 確認接手（`ok: true`）後，擴充功能會取消 Chrome 下載，並可顯示桌面通知說明 Chrome 下載列短暫出現「已取消」的原因。
4. 若 HyperDL 未執行或原生訊息不可用，擴充功能會自動 `resume` Chrome 下載，確保下載照常繼續不遺失。

### 已知限制

- HyperDL 下載引擎目前不支援轉傳瀏覽器 Cookie 或 `Referer` 標頭（`UseCookies = false`）。需要登入網站或具防盜鏈檢查的連結在 HyperDL 端可能會下載失敗，需手動改回 Chrome 重試。

## 原生訊息設定（建議）

1. 開啟擴充功能選項頁，複製**擴充功能 ID**。
2. 在 HyperDL 設定啟用「原生訊息」、貼上 ID 並儲存。
3. 回到 `chrome://extensions` 重新載入擴充功能。
4. 彈出視窗與右鍵選單會優先使用原生訊息；主機不可用時自動退回
   `hyperdl://`。

HyperDL 仍會套用自己的「瀏覽器擴充功能開啟下載前先確認」設定。

## 注意事項

- 本擴充功能未上架 Chrome Web Store，必須以開發人員模式載入。
- 支援 Chrome、Chromium 系瀏覽器與 Microsoft Edge（Edge 請使用
  `edge://extensions/` 開發人員模式）；HyperDL 會為 Chrome 與 Edge 註冊
  native messaging。
- 原生訊息與 `hyperdl://` 後備都需要先安裝 HyperDL。
- 更新時請下載新 ZIP、取代擴充功能資料夾，再於 `chrome://extensions/`
  按「重新載入」。
- Release 資產的 SHA-256 會公布於 `SHA256SUMS.txt`。
