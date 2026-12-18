# 安全性政策

## 支援版本

安全性修正提供給最新發布版本（目前為 **v1.4.1**），情況允許時也包含前一個版本。
v1.4.0 使用者應手動更新，因為其自動更新器無法偵測新版本。

## 回報安全漏洞

請優先透過儲存庫的 **Security → Advisories → Report a vulnerability** 私下回報；
若無法使用私下回報，再建立 GitHub Issue。

請勿在公開 Issue 中提供密碼、權杖、Cookie、私人網址或個人檔案。提供 HyperDL
版本、Windows 版本、受影響元件及簡要重現步驟即可。

## 更新信任

自動更新會以 release 的 `SHA256SUMS.txt` 驗證 checksum，且需要使用者明確確認。
installer 沒有 Authenticode 簽章；checksum 與 installer 來自同一個 GitHub
release，因此無法防止 release 本身遭入侵。請參閱
[更新安全與行為](docs/reference/UPDATE_SECURITY.zh-TW.md)。

其他語言版本：[English](SECURITY.md)。
