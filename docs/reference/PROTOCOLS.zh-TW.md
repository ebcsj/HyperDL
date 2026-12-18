# 支援的協定

## 已實作

- HTTP 及 HTTPS 直接檔案下載。
- 若伺服器確認支援 byte ranges 並提供已知的正長度，會探測 HTTP Range 並使用分段要求。
- 符合條件、支援 Range 的下載支援合作式動態分段（預設 64 MiB 以上）。
- 無法安全選擇分段下載時，回退為單一連線。

## 尚未實作

- FTP 或 FTPS。請勿在 HTTP 網址中輸入 FTP 憑證，也不要預期 FTP 網址可用。
- BitTorrent、magnet 連結或 tracker 操作。
- 靜默或強制更新；更新只從官方 GitHub Release 下載、驗證 checksum，並在
  使用者確認後安裝。

不會繞過 DRM 或受保護服務的存取控制。

其他語言版本：[English](PROTOCOLS.md)。
