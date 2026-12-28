# 威脅模型

## 受保護資產

- 使用者檔案及下載目的地。
- SQLite 下載 metadata 及可續傳的 `.part` 暫存檔。
- 使用者憑證；應用程式不提供協定憑證欄位。

## 信任邊界

- 網路回應視為不受信任，會先寫入暫存檔再完成檔案處理。
- HTTP 要求使用平台預設的 TLS 憑證驗證。
- 下載器不會啟動下載的執行檔或指令碼。
- 下載歷史儲存於使用者本機應用程式資料目錄。
- 剪貼簿網址監看為 opt-in 且預設關閉；啟用後僅偵測直接 HTTP/HTTPS 網址並填入
  本機介面，剪貼簿內容不會離開本機。
- Chrome 擴充功能「自動接管瀏覽器下載」為 opt-in 且預設關閉；啟用後僅將直接
  HTTP/HTTPS 網址與可選建議檔名（basename）送往本機 `com.ebcsj.hyperdl` 原生
  訊息主機，不會擷取或轉傳瀏覽器 Cookie 或標頭。
- 更新資訊與 installer 透過 HTTPS 從專案 GitHub Release 取得；installer 會以
  release 的 `SHA256SUMS.txt` 驗證 checksum，且只在使用者明確確認後啟動。

## 不支援範圍

不支援 DRM 規避、任意命令執行、遠端指令碼執行、BitTorrent、FTP/FTPS、外掛載入及
靜默／強制更新。

## 剩餘風險

同時建立許多連線可能增加遠端伺服器負載；使用者應優先選擇 Auto，並遵守伺服器限流要求。
即使傳輸成功，下載檔仍可能有害；開啟前應確認來源並掃描檔案。

更新 checksum 與 installer 來自同一個 release，且 installer 沒有 Authenticode
簽章；GitHub Release 若遭入侵，兩者可能同時被替換。請只從官方 Release 頁面下載，
並盡可能獨立核對公開的 checksum。

其他語言版本：[English](THREAT_MODEL.md)。
