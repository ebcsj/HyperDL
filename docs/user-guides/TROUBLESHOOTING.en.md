# HyperDL Troubleshooting

[繁體中文](TROUBLESHOOTING.md) | [English](TROUBLESHOOTING.en.md)

## The URL is rejected

- Only absolute HTTP and HTTPS URLs are supported. Use a direct file URL, not
  a home page, sign-in page, FTP address, or magnet link.
- Check for whitespace, spelling errors, and embedded credentials. HyperDL
  does not provide fields for website cookies or authorization tokens.
- Some sites require sign-in, a CAPTCHA, or a browser session during probing
  or download. Those workflows are outside the supported scope.

## The download fails or remains at zero speed

- Confirm that the server is reachable, the URL is still valid, and the file
  is available from your current network.
- Check whether Windows Firewall, a proxy, VPN, or network filter is blocking
  the connection.
- Make sure the destination drive has enough free space and the current user
  can write to the download folder.
- If the server does not support HTTP Range, HyperDL falls back to one
  connection. This is expected, although it may be slower than segmented
  downloading.
- An unknown total means the server did not provide a usable `Content-Length`.
  The download can still proceed, but percentage and ETA may be unavailable.

## Pause or resume is unavailable

Pause/Resume is supported only for segmented downloads with confirmed range
support and a known file size. The single-connection fallback has no resumable
offsets and its Pause command is disabled. If the server rejects Range, the
length is unknown, or probing is inconclusive, allow the download to finish or
cancel and start it again.

Before resuming, HyperDL probes the source and compares available file size,
ETag, Last-Modified, and range information. If the source changed or cannot be
validated again, the job stops to avoid combining data from different
versions.

## The file or `.part` temporary file is missing

- Check the configured download folder, or select a job and use
  `Open folder`.
- If a file with the same name already exists, the completed file may use a
  numbered name.
- `.part` is an incomplete temporary file. Cancelling keeps it so a segmented
  job can be resumed later. Removing a job from the list keeps the file;
  `Delete file and remove` deletes it together with the job. Do not rename or
  move a temporary file while it is in use.
- Single-connection downloads do not save a resumable session. If the
  application exits unexpectedly, that incomplete content cannot be resumed
  from the recovery list.

## Download history or settings cannot be loaded

HyperDL stores settings and download metadata in `%LOCALAPPDATA%\HyperDL`.
If the UI reports a database or settings error, close the application and
back up that folder first. Then check the user's disk space and folder
permissions. Do not delete the SQLite main file, `-wal`, or `-shm` files while
the application is running.

## The window disappeared

With `Minimize to the system tray` enabled (the default), closing or
minimizing the window hides HyperDL to the notification tray instead of
exiting. Double-click the tray icon to bring the window back; the tray
menu offers pause all, resume all, and a real exit. If no icon is visible,
start HyperDL again from the Start Menu — running instances are reused.

## SHA-256 verification reports a mismatch

A mismatch means the file on disk differs from the expected hash you pasted:
the source file changed, the download was corrupted, or the expected value
was mistyped. Re-download the file and compare again; do not open or trust a
mismatched file. HyperDL keeps the `.part`-free completed file on disk until
you delete it.

## Automatic update cannot find v1.4.1

v1.4.0's version parser rejected the `+<commit>` metadata that the .NET SDK
writes into the application version, so its updater never saw newer releases.
Install `HyperDL_1.4.1_Setup.exe` manually once. From v1.4.1 onward, use
**Check for updates now** in Settings if you do not want to wait for startup.

If you decline an update, its installer is deleted and the release tag is
remembered. Closing HyperDL cannot install it later. Use the manual check to
review it again.

## A scheduled download has not started

Scheduled jobs wait in the queue until their start time. Right-click the job
and choose `Schedule…`; clearing the box and confirming starts the job
immediately. Changing the schedule only applies to jobs that have not started
downloading yet.

## Native messaging does not connect

1. In the extension's options page, copy the **Extension ID**.
2. In HyperDL Settings, enable **Native messaging** and paste the ID, then
   save. This registers the host under the Chrome and Edge
   `NativeMessagingHosts\com.ebcsj.hyperdl` keys and writes a manifest under
   `%LOCALAPPDATA%\HyperDL`.
3. Reload the extension on `chrome://extensions`. If handoff still falls back
   to the `hyperdl://` protocol prompt, the host registration is missing or
   the ID does not match; the protocol fallback always works.

## Chrome auto-takeover resumes Chrome or fails in HyperDL

- If Chrome resumes its own download instead of handing it to HyperDL, verify
  HyperDL is running and the extension options page **Test connection**
  succeeds. Auto-takeover uses native messaging only and safely resumes Chrome
  whenever the desktop app is unreachable.
- If Chrome cancels the download (with a takeover notification) and HyperDL
  reports a failure, the link likely requires login cookies or a `Referer`
  header (`UseCookies = false` in `DownloadEngine`). Retry that download in
  Chrome instead.

## CLI commands print nothing

CLI commands require a running HyperDL instance (they communicate over the
local pipe) and a console parent; run them from cmd or PowerShell. If no
instance is running, start HyperDL first — `--import` is the one command
that also works as a cold start.

## Build or installation problems

- Development builds require Windows x64 and the .NET 8 SDK. Run
  `dotnet restore HyperDL.sln`, then
  `dotnet build HyperDL.sln -c Release`.
- Building Setup requires Inno Setup 6. If the compiler cannot be found,
  install it and retry `scripts\build-installer.ps1`.
- Because Setup is unsigned, Windows may show a SmartScreen warning. Run only
  installers obtained from a source you trust.
- If Setup or the application will not start, record the Windows version,
  error message, and reproduction steps. Remove private information from URLs
  before sharing logs.

See [supported protocols](../reference/PROTOCOLS.md),
the [user guide](USER_GUIDE.en.md), and the
[installation test checklist](../testing/INSTALL_UNINSTALL_TEST_CHECKLIST.md)
for more information.
