# HyperDL 架構

本文件描述目前程式碼的實際行為，不是未來設計提案。HyperDL 是 Windows WPF 桌面應用程式。
UI 負責協調下載工作；`HyperDL.Core` namespace 負責網址驗證、HTTP 探測、分段、檔案寫入、
進度、設定及恢復 metadata。相關類別依用途分資料夾，但保留原有 namespace。

## 下載流程

```mermaid
flowchart TD
    A[使用者輸入 HTTP 或 HTTPS 網址] --> B[驗證網址 scheme]
    B --> C[以 bytes=0-0 探測]
    C --> D{收到有效 206 且總長度已知？}
    D -- 是 --> E[規劃固定 byte ranges]
    E --> F[以有界緩衝區下載各範圍]
    F --> G[RandomAccess 寫入 .part]
    G --> H[將分段檢查點保存至 SQLite]
    H --> I[驗證分段及檔案長度]
    I --> J[將 .part 改名為完成檔案]
    D -- 否 --> K[單連線串流回退]
    K --> L[將回應串流寫入 .part]
    L --> M[如有 Content-Length 則驗證]
    M --> J
```

1. `MainWindow` 接受直接 HTTP/HTTPS 檔案網址，使用 `DownloadUrlValidator` 拒絕不支援的 scheme。
2. `HttpProbe` 要求 byte 0；只有伺服器回傳有效 `206 Partial Content` 與相符的 `Content-Range`
   時，才判定支援 Range。
3. 若未確認 Range 支援，或檔案大小不是已知正數，`DownloadEngine` 使用單一串流連線；否則先建立
   固定分段配置，再啟動 Workers。
4. 每個 Worker 將網路資料讀入有界緩衝區，然後直接寫入暫存檔。分段 Worker 使用
   `RandomAccess.WriteAsync` 寫至指定 offset；單連線回退則使用循序 `FileStream` 寫入。
5. 完成前會驗證資料、計算檔案 SHA-256，並將 `.part` 改名為正式檔案。下載器
   不會自動啟動已下載檔案；雜湊會提供給使用者驗證與複製。

## 分段與連線策略

- 支援 Auto、1、2、4、8、16、32、64 連線選項。
- Auto 依已知檔案大小選擇目標連線數；若無法提供足夠數量、且各段至少 4 MiB 的分段，實際數量會降低。
- 所有工作共用全域連線限制器；達到上限時，等待者以事件驅動方式停等，
  直到有名額釋放。
- 要求預設使用嚴格的 HTTP/1.1；實驗性設定可允許 HTTP/2 協商
  （`UseHttp2`，預設關閉）。
- 佇列工作可攜帶未來開始時間；排程的工作在取得併發名額前停等，遠期排程
  以每日重新排程的方式等待。
- 初始分段配置會保存。啟用動態分段時，閒置 Worker 可切分進行中的大範圍，
  更新後的分段圖會隨工作階段一併保存。
- 伺服器拒絕或無法可靠確認 Range 時會使用單連線回退。只有可保存的分段下載支援暫停及繼續。

## 記憶體與磁碟

網路資料以有界緩衝區讀取，再逐步寫入磁碟。HyperDL 不會以 `MemoryStream` 保存完整檔案或完整分段。
緩衝區大小依所選緩衝區模式（`Auto`、`LowRam`、`Balanced`、`Fast`）調整，並受全域
64 MiB 網路緩衝預算限制。整體程序記憶體也受 .NET Runtime、UI、
SQLite 及活動 Worker 數量影響，因此上述數值不是程序總記憶體上限。

已知大小的分段工作會建立相應大小的 `.part` 檔案。分段 offset 及檢查點另存於 SQLite；
資料庫不包含下載檔案內容。工作成功完成後會將暫存檔改名為正式檔案。

## 保存與恢復

資料庫位置為 `%LOCALAPPDATA%\HyperDL\hyperdl.db`；設定位於
`%LOCALAPPDATA%\HyperDL\settings.json`。資料庫保存下載 metadata 及分段 offset。
程式啟動時，會將先前處於下載中或暫停過程中的工作標記為可恢復。繼續前會重新探測來源，
並比較可取得的檔案大小、ETag、Last-Modified 及 Range 資訊，避免混合不同版本的資料。

未知長度或不支援 Range 的回退下載不會保存為可續傳工作階段，因此不具備該路徑的暫停／繼續
及當機恢復功能。

## 殼層整合

- 介面透過 `ThemeManager`、`Themes/Light.xaml`、`Themes/Dark.xaml` 與
  `Themes/Controls.xaml` 提供三態主題（`System`、`Light`、`Dark`），可即時追蹤
  Windows `AppsUseLightTheme` 切換，並以 `ThemedDialog` 顯示主題化對話框。
- 主視窗支援 Windows 工作列進度（`TaskbarItemInfo`）及拖放 HTTP/HTTPS 網址加入下載；
  開啟 `MinimizeToTray`（預設開啟）時，視窗會最小化並關閉到通知區；系統匣
  選單可還原視窗，並提供全部暫停、全部繼續與結束。
- 開啟 `ShowNotifications`（預設開啟）時，工作完成或失敗會顯示系統匣氣泡通知。
- 剪貼簿網址監看為 opt-in（`ClipboardMonitoring`，預設關閉）：偵測到新複製的
  直接 HTTP/HTTPS 網址時填入網址框；剪貼簿內容不會離開本機。
- 開啟 `ShutdownWhenComplete` 且所有佇列下載都完成時，HyperDL 會先詢問確認
  才關閉 Windows。
- Chrome 擴充功能支援英文／繁體中文介面、原生訊息 ping 測試、手動傳送的
  `hyperdl://` 後備，以及預設關閉的瀏覽器下載自動接管（`chrome.downloads.onCreated`
  僅走原生訊息，失敗時自動恢復 Chrome 下載）；可選的 `filename`／`name`
  參數會在 `HttpProbe` 之後繼續保留。native host 會驗證 extension ID，並為
  Chrome/Edge 寫入 manifest。擴充功能僅交付直接 HTTP/HTTPS 網址。

## 更新流程

- 更新檢查會比較 GitHub release tag 與應用程式版本；版本 precedence 會忽略
  `+<commit>` build metadata。
- installer 與 `SHA256SUMS.txt` 會下載到獨立暫存目錄；installer 在啟動前會
  再次驗證 SHA-256。
- 只有使用者明確確認才會執行 installer。拒絕後會刪除 installer、記錄略過版本，
  關閉程式也不會執行。
- 更新不佔用下載佇列的並行 slot。

## 目前支援範圍

- 支援 HTTP 及 HTTPS 直接檔案網址。
- 不支援 FTP/FTPS、BitTorrent、靜默更新，也不提供 DRM 或存取控制繞過。
- 下載及設定屬於使用者資料；一般解除安裝不會刪除下載目錄或 `%LOCALAPPDATA%\HyperDL`。

其他語言版本：[English](ARCHITECTURE.md)。

參考：[支援協定](reference/PROTOCOLS.zh-TW.md)、[威脅模型](reference/THREAT_MODEL.zh-TW.md)、
[使用指南](user-guides/USER_GUIDE.md)。
